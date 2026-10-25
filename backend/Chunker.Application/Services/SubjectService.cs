using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Subjects;
using Chunker.Application.Interfaces;
using Chunker.Application.Mappings;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

/// <summary>
/// CRUD de materias usando el repositorio GENÉRICO IRepository&lt;Subject&gt;:
/// como Subject no necesita consultas especiales, no hace falta un
/// repositorio específico (contraste con IUserRepository).
/// Flujo de cada operación: validar DTO → cargar/mapear entidad →
/// tocar el repositorio → confirmar con Unit of Work → devolver DTO.
///
/// LECTURA PARA EL HUB (datos por materia): GetAll/GetById además COMPONEN los datos
/// por materia (repasos vencidos, próximo repaso, última actividad y urgencia). Los
/// agregados vienen de <see cref="ISubjectRepository"/> (GROUP BY en SQL) y la urgencia
/// reutiliza <see cref="ReviewUrgencyCalculator"/> por TEMA (cada tema es un grupo) y luego
/// colapsa a materia con el peor caso de sus temas.
/// Create/Update no componen nada: ver ToDto en SubjectMappings.
/// </summary>
public class SubjectService : ISubjectService
{
    private readonly IRepository<Subject> _subjects;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateSubjectDto> _createValidator;
    private readonly IValidator<UpdateSubjectDto> _updateValidator;
    private readonly ISubjectRepository _subjectAggregates;
    private readonly ICardRepository _cards;
    private readonly IStudyRepository _study;
    private readonly IStudyService _studyService;

    public SubjectService(
        IRepository<Subject> subjects,
        IUnitOfWork unitOfWork,
        IValidator<CreateSubjectDto> createValidator,
        IValidator<UpdateSubjectDto> updateValidator,
        ISubjectRepository subjectAggregates,
        ICardRepository cards,
        IStudyRepository study,
        IStudyService studyService)
    {
        _subjects = subjects;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _subjectAggregates = subjectAggregates;
        _cards = cards;
        _study = study;
        _studyService = studyService;
    }

    public async Task<List<SubjectDto>> GetAllAsync(CancellationToken ct = default)
    {
        var all = await _subjects.GetAllAsync(ct);
        var (agregados, urgencias) = await CargarDatosPorMateriaAsync(ct);
        // LINQ: proyección entidad → DTO antes de salir de la capa Application.
        return all.OrderBy(s => s.Name)
            .Select(s => s.ToDto(agregados.GetValueOrDefault(s.Id), urgencias.GetValueOrDefault(s.Id)))
            .ToList();
    }

    public async Task<SubjectDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var subject = await _subjects.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Materia", id);
        var (agregados, urgencias) = await CargarDatosPorMateriaAsync(ct);
        return subject.ToDto(agregados.GetValueOrDefault(id), urgencias.GetValueOrDefault(id));
    }

    /// <summary>
    /// Datos por materia para el hub: el agregado (GROUP BY) y la urgencia de cada materia.
    /// Referencia temporal: AHORA (UTC). POR QUÉ NO EL FIN DEL DÍA COMO EN SuggestionService:
    /// el hub no recibe fecha; "vencido" aquí es NextReview ≤ ahora, la misma definición que
    /// ReviewsDue y que la cola de repaso (CardService/StudyService usan DateTime.UtcNow).
    /// </summary>
    private async Task<(Dictionary<Guid, SubjectAggregate> Agregados, Dictionary<Guid, string> Urgencias)>
        CargarDatosPorMateriaAsync(CancellationToken ct)
    {
        var ahora = DateTime.UtcNow;
        var agregados = (await _subjectAggregates.GetAggregatesAsync(ahora, ct))
            .ToDictionary(a => a.SubjectId);

        // Proyección LIVIANA de TODAS las tarjetas aprobadas (B5, design D9): una sola consulta que
        // reemplaza el par GetCardContextsAsync + ListCardsByTopicsWithScheduleAsync. Trae solo las
        // columnas de urgencia (CardId/TopicId/SubjectId/NextReview/Interval), vencidas o no.
        var inputs = await _cards.ListUrgencyInputsAsync(ct);
        if (inputs.Count == 0) return (agregados, new());

        // Señales compartidas con el Puente: dominio (Fase 6) e ilusión (D-41).
        var dominio = await _studyService.GetMasteryAsync(ct);
        var temasDominados = dominio.Mastered.Select(d => d.TopicId).ToHashSet();

        // La ilusión solo se mide sobre las VENCIDAS (NextReview ≤ ahora): son las que pueden marcar
        // atraso. POR QUÉ EL IF: sin vencidas no hay nada que consultar, y evitamos una consulta vacía.
        var vencidasIds = inputs.Where(i => i.NextReview <= ahora).Select(i => i.CardId).ToList();
        var tarjetasConIlusion = new HashSet<Guid>();
        if (vencidasIds.Count > 0)
        {
            var recientes = await _study.GetRecentGradesAsync(vencidasIds, ct);
            tarjetasConIlusion = vencidasIds
                .Where(id => recientes.TryGetValue(id, out var lista) && IllusionDetector.IsIllusion(lista))
                .ToHashSet();
        }

        // CRITERIO POR TARJETA + COLAPSO A MATERIA (spec subject-study-overview): se calcula la urgencia
        // de CADA TEMA (el grupo de la spec, con TODAS sus tarjetas, vencidas o no — el criterio por
        // tarjeta ignora solo las que no llegaron a su umbral) y la materia toma el PEOR caso de sus temas.
        // Un tema sin ninguna tarjeta no aparece en inputs, así que se ignora solo.
        var urgencias = inputs
            .GroupBy(i => i.TopicId)
            .Select(g => (g.First().SubjectId,
                          Urgencia: ReviewUrgencyCalculator.Calculate(g.ToList(), temasDominados, tarjetasConIlusion, ahora)))
            .GroupBy(t => t.SubjectId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(t => t.Urgencia).Aggregate(PeorUrgencia).Name());

        return (agregados, urgencias);
    }

    /// <summary>
    /// Entre dos urgencias de temas, devuelve la PEOR para la materia. Orden: vencido > aTiempo > opcional.
    /// POR QUÉ "OPCIONAL" SOLO SI TODOS LOS TEMAS LO SON: basta un tema que no esté dominado
    /// para que la materia no se pueda saltar sin costo. Se usa un ranking explícito (no el
    /// valor numérico del enum) para que el orden no dependa del orden de declaración.
    /// </summary>
    private static SuggestionUrgency PeorUrgencia(SuggestionUrgency a, SuggestionUrgency b) =>
        Rango(a) >= Rango(b) ? a : b;

    private static int Rango(SuggestionUrgency urgencia) => urgencia switch
    {
        SuggestionUrgency.Overdue => 2,
        SuggestionUrgency.OnTime => 1,
        SuggestionUrgency.Optional => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(urgencia), urgencia, null),
    };

    public async Task<SubjectDto> CreateAsync(CreateSubjectDto dto, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, ct);

        var subject = dto.ToEntity();
        await _subjects.AddAsync(subject, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return subject.ToDto();
    }

    public async Task<SubjectDto> UpdateAsync(Guid id, UpdateSubjectDto dto, CancellationToken ct = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, ct);

        var subject = await _subjects.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Materia", id);

        dto.ApplyTo(subject);
        _subjects.Update(subject);
        await _unitOfWork.SaveChangesAsync(ct);

        return subject.ToDto();
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var subject = await _subjects.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Materia", id);

        _subjects.Remove(subject);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    public async Task<SubjectDto> PauseAsync(Guid id, PauseSubjectDto dto, CancellationToken ct = default)
    {
        var subject = await _subjects.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Materia", id);

        // Pausar NO toca ninguna fecha de repaso (design D10): solo marca el estado.
        subject.PausedAt = DateTime.UtcNow;
        subject.PauseReason = string.IsNullOrWhiteSpace(dto.Reason) ? null : dto.Reason.Trim();
        subject.PauseUntil = dto.Until;
        subject.ResumedAt = null;

        _subjects.Update(subject);
        await _unitOfWork.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }

    public async Task<SubjectDto> ResumeAsync(Guid id, CancellationToken ct = default)
    {
        var subject = await _subjects.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Materia", id);

        var ahora = DateTime.UtcNow;
        // Vencidas aprobadas de ESTA materia (mismo criterio que la cola): deciden activa vs. regreso.
        var vencidas = await _cards.CountDueAsync(ahora, new[] { id }, ct);

        subject.PausedAt = null;
        subject.PauseReason = null;
        subject.PauseUntil = null;
        // Si caben en el tope, vuelve directo a ACTIVA (ResumedAt nulo). Si no, entra en REGRESO.
        subject.ResumedAt = ReturnPlan.FitsInCap(vencidas) ? null : ahora;

        _subjects.Update(subject);
        await _unitOfWork.SaveChangesAsync(ct);
        return await GetByIdAsync(id, ct);
    }
}
