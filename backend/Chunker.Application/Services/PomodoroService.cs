using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Notes;
using Chunker.Application.DTOs.Pomodoros;
using Chunker.Application.Interfaces;
using Chunker.Application.Mappings;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

/// <summary>
/// Registro de sesiones Pomodoro. Reglas de negocio pequeñas pero reales:
/// una sesión no se puede completar dos veces, y las distracciones solo se
/// anotan en sesiones abiertas (una sesión terminada es historia inmutable).
/// </summary>
public class PomodoroService : IPomodoroService
{
    private readonly IRepository<PomodoroSession> _sessions;
    private readonly IRepository<Subject> _subjects;
    private readonly IRepository<Topic> _topics;
    private readonly IRepository<Distraction> _distractions;
    private readonly IBitacoraRepository _bitacora;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<StartPomodoroDto> _startValidator;
    private readonly IValidator<CompletePomodoroDto> _completeValidator;
    private readonly IValidator<CreateDistractionDto> _distractionValidator;

    public PomodoroService(
        IRepository<PomodoroSession> sessions,
        IRepository<Subject> subjects,
        IRepository<Topic> topics,
        IRepository<Distraction> distractions,
        IBitacoraRepository bitacora,
        IUnitOfWork unitOfWork,
        IValidator<StartPomodoroDto> startValidator,
        IValidator<CompletePomodoroDto> completeValidator,
        IValidator<CreateDistractionDto> distractionValidator)
    {
        _sessions = sessions;
        _subjects = subjects;
        _topics = topics;
        _distractions = distractions;
        _bitacora = bitacora;
        _unitOfWork = unitOfWork;
        _startValidator = startValidator;
        _completeValidator = completeValidator;
        _distractionValidator = distractionValidator;
    }

    public async Task<PomodoroSessionDto> StartAsync(StartPomodoroDto dto, CancellationToken ct = default)
    {
        await _startValidator.ValidateAndThrowAsync(dto, ct);

        var subject = await _subjects.GetByIdAsync(dto.SubjectId, ct)
            ?? throw new NotFoundException("Materia", dto.SubjectId);

        // Fase 8.2: en modo TRABAJO la apertura es obligatoria. La regla vive
        // aquí (no en el validador de FluentValidation) porque depende de un
        // dato que solo el servicio conoce: el TIPO de la materia.
        var esTrabajo = subject.Tipo == TipoMateria.Trabajo;
        if (esTrabajo)
        {
            if (string.IsNullOrWhiteSpace(dto.Objetivo))
                throw new ConflictException("En un proyecto de trabajo, declara el objetivo del bloque antes de empezar.");
            if (dto.Objetivo.Trim().Length > 300)
                throw new ConflictException("El objetivo no puede pasar de 300 caracteres.");
            if (dto.EstimadoMin is not int est || est < 1 || est > 480)
                throw new ConflictException("Estima cuántos minutos crees que tomará (1–480).");
        }

        // El tema debe existir Y pertenecer a la materia indicada: coherencia
        // de la jerarquía del chunking (no estudiar "Hooks" bajo "Álgebra").
        var topic = await _topics.GetByIdAsync(dto.TopicId, ct)
            ?? throw new NotFoundException("Tema", dto.TopicId);
        if (topic.SubjectId != dto.SubjectId)
            throw new ConflictException("El tema no pertenece a la materia indicada.");

        var session = new PomodoroSession
        {
            Id = Guid.NewGuid(),
            SubjectId = dto.SubjectId,
            TopicId = dto.TopicId,
            FaseFocoMin = dto.FaseFocoMin,
            FaseNotasMin = dto.FaseNotasMin,
            FaseSinPantallaMin = dto.FaseSinPantallaMin,
            // Fase 7.1: sin modo explícito → Temporizador (comportamiento de
            // siempre). El validador ya garantizó que la cadena sea válida.
            Modo = Enum.TryParse<ModoSesion>(dto.Modo, out var modo) ? modo : ModoSesion.Temporizador,
            // Fase 8.2: la apertura solo se guarda en trabajo (en estudio no
            // aplica, aunque el cliente los mandara por error).
            Objetivo = esTrabajo ? dto.Objetivo!.Trim() : null,
            EstimadoMin = esTrabajo ? dto.EstimadoMin : null,
            StartedAt = DateTime.UtcNow
        };

        await _sessions.AddAsync(session, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return session.ToDto();
    }

    public async Task<PomodoroSessionDto> CompleteAsync(
        Guid id, CompletePomodoroDto? dto = null, CancellationToken ct = default)
    {
        if (dto is not null) await _completeValidator.ValidateAndThrowAsync(dto, ct);

        var session = await _sessions.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Sesión Pomodoro", id);

        if (session.CompletedAt is not null)
            throw new ConflictException("Esta sesión ya fue completada.");

        session.CompletedAt = DateTime.UtcNow;

        // Fase 7.3: duraciones REALES medidas por el frontend. Se ignoran
        // valores negativos (dato corrupto) en vez de guardarlos.
        if (dto?.FocoRealSeg is int foco && foco >= 0) session.FocoRealSeg = foco;
        if (dto?.NotasRealSeg is int notas && notas >= 0) session.NotasRealSeg = notas;

        // Fase 8.2: cierre del bloque de trabajo. "Logrado" es la señal
        // anti-ilusión de ejecución (haber ocupado la silla no es haber
        // avanzado); la bitácora es opcional.
        //
        // Fase 12.1 (enmienda a D-56): `Bitacora` ya NO implica Trabajo. Una sesión
        // de ESTUDIO cuyo video resultó procedimental se cierra guardando aquí lo
        // que hizo, sin crear ninguna Note. Por eso este bloque NO mira el tipo de
        // la materia: lo que distingue un caso del otro es `Logrado`/`Objetivo`
        // (solo Trabajo los rellena), no la presencia de bitácora.
        if (dto?.Logrado is bool logrado) session.Logrado = logrado;
        if (!string.IsNullOrWhiteSpace(dto?.Bitacora))
            session.Bitacora = dto.Bitacora.Trim();

        _sessions.Update(session);
        await _unitOfWork.SaveChangesAsync(ct);

        return session.ToDto();
    }

    /// <summary>
    /// Fase 7.4: cuánto descanso toca por lo trabajado. Delega en la función
    /// pura; el servicio no conoce la tabla (existe una sola vez).
    /// </summary>
    public DescansoSugeridoDto CalcularDescanso(int trabajadoSeg)
    {
        var trabajadoMin = Math.Max(0, trabajadoSeg) / 60;
        return new DescansoSugeridoDto(trabajadoMin, CalculadoraDescanso.DescansoMin(trabajadoMin));
    }

    public async Task<DistractionDto> AddDistractionAsync(
        Guid sessionId, CreateDistractionDto dto, CancellationToken ct = default)
    {
        await _distractionValidator.ValidateAndThrowAsync(dto, ct);

        var session = await _sessions.GetByIdAsync(sessionId, ct)
            ?? throw new NotFoundException("Sesión Pomodoro", sessionId);

        if (session.CompletedAt is not null)
            throw new ConflictException("La sesión ya terminó; no admite más distracciones.");

        var distraction = new Distraction
        {
            Id = Guid.NewGuid(),
            PomodoroSessionId = sessionId,
            Texto = dto.Texto.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        await _distractions.AddAsync(distraction, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return distraction.ToDto();
    }

    public async Task<List<DistractionDto>> GetDistractionsAsync(Guid sessionId, CancellationToken ct = default)
    {
        if (!await _sessions.ExistsAsync(sessionId, ct))
            throw new NotFoundException("Sesión Pomodoro", sessionId);

        var list = await _distractions.ListAsync(d => d.PomodoroSessionId == sessionId, ct);
        return list.OrderBy(d => d.CreatedAt).Select(d => d.ToDto()).ToList();
    }

    // ---------------------------- Fase 12.3 ----------------------------

    public async Task<List<BitacoraEntradaDto>> GetBitacoraAsync(
        Guid subjectId, CancellationToken ct = default)
    {
        if (!await _subjects.ExistsAsync(subjectId, ct))
            throw new NotFoundException("Materia", subjectId);

        return await _bitacora.ListBySubjectAsync(subjectId, ct);
    }

    public async Task<MarkdownExportDto> GetBitacoraMarkdownAsync(
        Guid subjectId, CancellationToken ct = default)
    {
        var subject = await _subjects.GetByIdAsync(subjectId, ct)
            ?? throw new NotFoundException("Materia", subjectId);

        var entradas = await _bitacora.ListBySubjectAsync(subjectId, ct);
        return BitacoraMarkdownExporter.Generar(subject.Nombre, entradas);
    }
}
