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

        // Cola de vencidas: MISMO criterio que la cola de repaso (ListDueAsync con ahora),
        // sin duplicar la consulta; cada tarjeta trae nota→tema→materia.
        var vencidas = await _cards.ListDueAsync(ahora, ct: ct);

        // Señales compartidas con el Puente: dominio (Fase 6) e ilusión (D-41).
        var dominio = await _studyService.GetMasteryAsync(ct);
        var temasDominados = dominio.Mastered.Select(d => d.TopicId).ToHashSet();

        // La ilusión solo se mide sobre las vencidas (son el grupo que puede marcar atraso).
        // POR QUÉ EL IF: sin vencidas no hay nada que consultar, y evitamos una consulta vacía.
        var tarjetasConIlusion = new HashSet<Guid>();
        if (vencidas.Count > 0)
        {
            var recientes = await _study.GetRecentGradesAsync(vencidas.Select(c => c.Id).ToList(), ct);
            tarjetasConIlusion = vencidas
                .Where(c => recientes.TryGetValue(c.Id, out var lista) && IllusionDetector.IsIllusion(lista))
                .Select(c => c.Id)
                .ToHashSet();
        }

        // COLAPSO SOBRE TODOS LOS TEMAS (spec subject-study-overview): la urgencia de la materia
        // considera cada tema que tenga tarjetas, estén vencidas o no. POR QUÉ NO SOLO LAS VENCIDAS:
        // un tema no dominado con tarjetas a tiempo debe seguir pesando como "aTiempo"; si solo
        // miráramos las vencidas, una materia con un tema dominado atrasado saldría "opcional" aunque
        // tuviera otro tema pendiente, y el hub la marcaría como saltable sin costo.
        // Para encontrar esos temas usamos consultas que ya existen (sin tocar interfaces): primero
        // la proyección liviana de todas las tarjetas, después las tarjetas completas de esos temas.
        var contextos = await _study.GetCardContextsAsync(ct);
        var temaIds = contextos.Select(c => c.TopicId).Distinct().ToList();
        if (temaIds.Count == 0) return (agregados, new());
        var tarjetasDeTemas = await _study.ListCardsByTopicsWithScheduleAsync(temaIds, ct);

        // Las vencidas se agrupan por tema: es el grupo que mide el calculador (sin cambios).
        var vencidasPorTema = vencidas
            .Where(c => c.Note?.Topic is not null)
            .GroupBy(c => c.Note!.Topic!.Id)
            .ToDictionary(g => g.Key, g => g.ToList());

        // CRITERIO POR TEMA + COLAPSO A MATERIA: primero se calcula la urgencia de CADA TEMA
        // (el grupo de la spec), y después la materia toma el PEOR caso de sus temas.
        // POR QUÉ NO CALCULAR POR MATERIA DIRECTO: el intervalo mayor de la materia subiría el
        // umbral para todas sus tarjetas y ocultaría el atraso de un tema chico (un tema con
        // una tarjeta de intervalo 2 atrasada quedaría tapado por otro con intervalo 60).
        // Un tema sin ninguna tarjeta no aparece en tarjetasDeTemas, así que se ignora solo.
        var urgencias = tarjetasDeTemas
            .Where(c => c.Note?.Topic is not null)
            .GroupBy(c => c.Note!.Topic!.Id)
            .Select(g => (SubjectId: g.First().Note!.Topic!.SubjectId,
                          Urgencia: UrgenciaDelTema(g.Key, vencidasPorTema, temasDominados, tarjetasConIlusion, ahora)))
            .GroupBy(t => t.SubjectId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(t => t.Urgencia).Aggregate(PeorUrgencia).Name());

        return (agregados, urgencias);
    }

    /// <summary>
    /// Urgencia de UN tema dentro del colapso a materia.
    /// - Con vencidas: se delega en <see cref="ReviewUrgencyCalculator"/> (mismo criterio del
    ///   Puente: dominado → opcional, ilusión o atraso ≥ umbral → vencido, si no → aTiempo).
    /// - Sin vencidas: no hay atraso que medir. POR QUÉ: el calculador exige un grupo con tarjetas
    ///   vencidas para medir el atraso; aquí la única señal disponible es el dominio. Dominado →
    ///   opcional (el tema no pide repaso); no dominado → aTiempo (tiene tarjetas que repasar a
    ///   tiempo, y eso impide que la materia salga "opcional").
    /// </summary>
    private static SuggestionUrgency UrgenciaDelTema(
        Guid temaId,
        Dictionary<Guid, List<Card>> vencidasPorTema,
        ISet<Guid> temasDominados,
        ISet<Guid> tarjetasConIlusion,
        DateTime ahora)
    {
        if (vencidasPorTema.TryGetValue(temaId, out var vencidasDelTema))
            return ReviewUrgencyCalculator.Calculate(vencidasDelTema, temasDominados, tarjetasConIlusion, ahora);

        return temasDominados.Contains(temaId) ? SuggestionUrgency.Optional : SuggestionUrgency.OnTime;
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
}
