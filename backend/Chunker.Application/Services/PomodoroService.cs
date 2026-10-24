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
    private readonly IJournalRepository _journal;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<StartPomodoroDto> _startValidator;
    private readonly IValidator<CompletePomodoroDto> _completeValidator;
    private readonly IValidator<CreateDistractionDto> _distractionValidator;

    public PomodoroService(
        IRepository<PomodoroSession> sessions,
        IRepository<Subject> subjects,
        IRepository<Topic> topics,
        IRepository<Distraction> distractions,
        IJournalRepository journal,
        IUnitOfWork unitOfWork,
        IValidator<StartPomodoroDto> startValidator,
        IValidator<CompletePomodoroDto> completeValidator,
        IValidator<CreateDistractionDto> distractionValidator)
    {
        _sessions = sessions;
        _subjects = subjects;
        _topics = topics;
        _distractions = distractions;
        _journal = journal;
        _unitOfWork = unitOfWork;
        _startValidator = startValidator;
        _completeValidator = completeValidator;
        _distractionValidator = distractionValidator;
    }

    public async Task<PomodoroSessionDto> StartAsync(StartPomodoroDto dto, CancellationToken ct = default)
    {
        await _startValidator.ValidateAndThrowAsync(dto, ct);

        // Requirement "No iniciar un pomodoro con otro pendiente de cierre"
        // (design.md D5/D6, tarea 3.7/3.8): si queda un ciclo sin resolver, no
        // se deja empezar uno nuevo — hay que resolver el pendiente primero.
        // OJO: esto NO mira EnCurso/Pausado (esos son "ya hay un ciclo activo",
        // una cuestión distinta y fuera de alcance aquí); solo PendienteDeCierre.
        var pendientes = await _sessions.ListAsync(s => s.Status == PomodoroStatus.PendingClosure, ct);
        if (pendientes.Count > 0)
            throw new ConflictException("Hay un pomodoro pendiente de cierre sin resolver; resuélvelo antes de empezar otro.");

        var subject = await _subjects.GetByIdAsync(dto.SubjectId, ct)
            ?? throw new NotFoundException("Materia", dto.SubjectId);

        // Fase 8.2: en modo TRABAJO la apertura es obligatoria. La regla vive
        // aquí (no en el validador de FluentValidation) porque depende de un
        // dato que solo el servicio conoce: el TIPO de la materia.
        var esTrabajo = subject.Type == SubjectType.Work;
        if (esTrabajo)
        {
            if (string.IsNullOrWhiteSpace(dto.Goal))
                throw new ConflictException("En un proyecto de trabajo, declara el objetivo del bloque antes de empezar.");
            if (dto.Goal.Trim().Length > 300)
                throw new ConflictException("El objetivo no puede pasar de 300 caracteres.");
            if (dto.EstimatedMin is not int est || est < 1 || est > 480)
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
            FocusPhaseMin = dto.FocusPhaseMin,
            NotesPhaseMin = dto.NotesPhaseMin,
            OffScreenPhaseMin = dto.OffScreenPhaseMin,
            // Fase 7.1: sin modo explícito → Temporizador (comportamiento de
            // siempre). El validador ya garantizó que la cadena sea válida.
            Mode = EnumPersistence.TryParseSessionMode(dto.Mode, false, out var modo) ? modo : SessionMode.Timer,
            // Fase 8.2: la apertura solo se guarda en trabajo (en estudio no
            // aplica, aunque el cliente los mandara por error).
            Goal = esTrabajo ? dto.Goal!.Trim() : null,
            EstimatedMin = esTrabajo ? dto.EstimatedMin : null,
            StartedAt = DateTime.UtcNow,
            // Tarea 3.1/3.2 (design.md D1): estado explícito desde el alta.
            // Antes se inferia de CompletedAt; ahora toda sesión nueva nace
            // EnCurso de forma explícita, sin depender del default del enum.
            Status = PomodoroStatus.InProgress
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

        // Tarea 3.7/3.8 (design.md D6): el mismo endpoint resuelve TANTO el
        // cierre normal (EnCurso) COMO el camino "con nota" de un pendiente de
        // cierre (PendienteDeCierre) — un único flujo de completar en vez de
        // duplicarlo. Solo un estado YA terminal (Completo/Incompleto/
        // Cancelado) es conflicto: completar dos veces, o completar algo que
        // ya se cerró sin nota.
        if (session.Status is PomodoroStatus.Complete or PomodoroStatus.Incomplete or PomodoroStatus.Cancelled)
            throw new ConflictException("Esta sesión ya fue completada.");

        session.CompletedAt = DateTime.UtcNow;
        session.Status = PomodoroStatus.Complete;

        // Fase 7.3: duraciones REALES medidas por el frontend. Se ignoran
        // valores negativos (dato corrupto) en vez de guardarlos.
        if (dto?.ActualFocusSec is int foco && foco >= 0) session.ActualFocusSec = foco;
        if (dto?.ActualNotesSec is int notas && notas >= 0) session.ActualNotesSec = notas;

        // Fase 8.2: cierre del bloque de trabajo. "Logrado" es la señal
        // anti-ilusión de ejecución (haber ocupado la silla no es haber
        // avanzado); la bitácora es opcional.
        //
        // Fase 12.1 (enmienda a D-56): `Bitacora` ya NO implica Trabajo. Una sesión
        // de ESTUDIO cuyo video resultó procedimental se cierra guardando aquí lo
        // que hizo, sin crear ninguna Note. Por eso este bloque NO mira el tipo de
        // la materia: lo que distingue un caso del otro es `Logrado`/`Objetivo`
        // (solo Trabajo los rellena), no la presencia de bitácora.
        if (dto?.Achieved is bool logrado) session.Achieved = logrado;
        if (!string.IsNullOrWhiteSpace(dto?.Journal))
            session.Journal = dto.Journal.Trim();

        _sessions.Update(session);
        await _unitOfWork.SaveChangesAsync(ct);

        return session.ToDto();
    }

    /// <summary>
    /// Fase 7.4: cuánto descanso toca por lo trabajado. Delega en la función
    /// pura; el servicio no conoce la tabla (existe una sola vez).
    /// </summary>
    public SuggestedBreakDto CalculateBreak(int workedSec)
    {
        var trabajadoMin = Math.Max(0, workedSec) / 60;
        return new SuggestedBreakDto(trabajadoMin, BreakCalculator.BreakMin(trabajadoMin));
    }

    /// <summary>
    /// Tarea 3.3/3.4 (design.md D3/D6): pausa suave y reanudable. Solo se puede
    /// pausar un ciclo EnCurso (pausar uno ya pausado o cerrado es un conflicto,
    /// no un no-op silencioso: el usuario necesita saber que algo no cuadra).
    /// </summary>
    public async Task<PomodoroSessionDto> PauseAsync(Guid id, CancellationToken ct = default)
    {
        var session = await _sessions.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Sesión Pomodoro", id);

        if (session.Status != PomodoroStatus.InProgress)
            throw new ConflictException("Solo se puede pausar una sesión en curso.");

        // D3: el reloj que manda es el del SERVIDOR, no el del cliente — así el
        // límite de pausa (evaluado al reanudar) también atrapa "se cortó la luz".
        session.Status = PomodoroStatus.Paused;
        session.PausedAt = DateTime.UtcNow;

        _sessions.Update(session);
        await _unitOfWork.SaveChangesAsync(ct);

        return session.ToDto();
    }

    /// <summary>
    /// Tarea 3.3/3.4 (design.md D3/D6): reanuda un ciclo Pausado. El límite de
    /// pausa (<see cref="PomodoroLimits.PauseLimitMinutes"/>) se evalúa AQUÍ,
    /// contra PausedAt guardado por el servidor: si ya se superó, el ciclo no
    /// vuelve a EnCurso sino que pasa a PendienteDeCierre (anti-"snooze
    /// infinito", LHTL). El tiempo pausado NO se cuenta como foco: este método
    /// no toca ActualFocusSec, que es responsabilidad exclusiva del frontend
    /// al medir y mandar en /complete.
    /// </summary>
    public async Task<PomodoroSessionDto> ResumeAsync(Guid id, CancellationToken ct = default)
    {
        var session = await _sessions.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Sesión Pomodoro", id);

        if (session.Status != PomodoroStatus.Paused)
            throw new ConflictException("Solo se puede reanudar una sesión pausada.");

        // El mecanismo de límite ahora vive centralizado (ver EvaluatePauseLimitAsync):
        // si ya se superó, esto deja la sesión en PendienteDeCierre y la persiste.
        await EvaluatePauseLimitAsync(session, ct);

        if (session.Status != PomodoroStatus.PendingClosure)
        {
            session.Status = PomodoroStatus.InProgress;
            session.PausedAt = null;

            _sessions.Update(session);
            await _unitOfWork.SaveChangesAsync(ct);
        }

        return session.ToDto();
    }

    /// <summary>
    /// Tarea 3.5/3.6 (design.md D4/D6): salida de EMERGENCIA. Cualquier estado
    /// "vivo" del ciclo (EnCurso o Pausado) puede terminar; un estado ya
    /// cerrado no (409). NO se toca ActualFocusSec: el tiempo de foco ya hecho
    /// es responsabilidad exclusiva del frontend al medir y mandar en /complete,
    /// igual que en pause/resume — terminar no lo pisa ni lo pierde.
    /// </summary>
    public async Task<PomodoroSessionDto> TerminateAsync(Guid id, CancellationToken ct = default)
    {
        var session = await _sessions.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Sesión Pomodoro", id);

        if (session.Status != PomodoroStatus.InProgress && session.Status != PomodoroStatus.Paused)
            throw new ConflictException("Solo se puede terminar una sesión en curso o pausada.");

        session.Status = PomodoroStatus.PendingClosure;

        _sessions.Update(session);
        await _unitOfWork.SaveChangesAsync(ct);

        return session.ToDto();
    }

    /// <summary>
    /// G4: el frontend llama aquí ANTES de limpiar su estado local, así que el cierre
    /// queda en el servidor. Solo desde EnCurso o Pausado; el resto es 409.
    /// </summary>
    public async Task<PomodoroSessionDto> CancelAsync(Guid id, CancellationToken ct = default)
    {
        var session = await _sessions.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Sesión Pomodoro", id);

        if (session.Status != PomodoroStatus.InProgress && session.Status != PomodoroStatus.Paused)
            throw new ConflictException("Solo se puede cancelar una sesión en curso o pausada.");

        session.Status = PomodoroStatus.Cancelled;

        _sessions.Update(session);
        await _unitOfWork.SaveChangesAsync(ct);

        return session.ToDto();
    }

    public async Task<PomodoroSessionDto> EvaluatePauseLimitAsync(Guid id, CancellationToken ct = default)
    {
        var session = await _sessions.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Sesión Pomodoro", id);

        await EvaluatePauseLimitAsync(session, ct);

        return session.ToDto();
    }

    /// <summary>
    /// CONCEPTO (design.md D3): el límite de pausa se evalúa AL CONSULTAR, no
    /// solo cuando el usuario pulsa "reanudar" — así atrapa también "se cortó
    /// la luz" / "cerró la pestaña y no volvió". Centraliza aquí la regla para
    /// que ResumeAsync y, más adelante, GET /pomodoros/pendiente (tarea 3.7/3.8)
    /// compartan la MISMA evaluación en vez de reimplementarla cada uno.
    /// POR QUÉ privado + sobrecarga pública por id: el llamador interno
    /// (ResumeAsync) ya tiene la entidad en mano y evita un segundo roundtrip;
    /// el llamador externo (futuro GET /pendiente) solo tiene el id.
    /// </summary>
    private async Task EvaluatePauseLimitAsync(PomodoroSession session, CancellationToken ct)
    {
        if (session.Status != PomodoroStatus.Paused || session.PausedAt is not DateTime pausedAt)
            return;

        var elapsed = DateTime.UtcNow - pausedAt;
        if (elapsed.TotalMinutes <= PomodoroLimits.PauseLimitMinutes)
            return;

        // Se agotó el margen de pausa: no hay timer que reanudar, hay que
        // resolver el pendiente (tarea 3.5/3.6 construye ese flujo).
        session.Status = PomodoroStatus.PendingClosure;

        _sessions.Update(session);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Tarea 3.7/3.8 (design.md D5/D6): el ciclo activo que `/estudiar` debe
    /// retomar o resolver al entrar. "Activo" = EnCurso, Pausado o
    /// PendienteDeCierre; se toma el más reciente (StartedAt) si hubiera más
    /// de uno. Antes de devolver una sesión Pausada se reevalúa el límite de
    /// pausa (misma regla que Resume, centralizada en
    /// <see cref="EvaluatePauseLimitAsync(PomodoroSession, CancellationToken)"/>)
    /// para que una pausa ya vencida no llegue al frontend como "Pausado"
    /// desactualizado.
    /// </summary>
    public async Task<PomodoroSessionDto?> GetPendingAsync(CancellationToken ct = default)
    {
        var activas = await _sessions.ListAsync(
            s => s.Status == PomodoroStatus.InProgress
                || s.Status == PomodoroStatus.Paused
                || s.Status == PomodoroStatus.PendingClosure,
            ct,
            tracked: true);

        var session = activas.OrderByDescending(s => s.StartedAt).FirstOrDefault();
        if (session is null) return null;

        await EvaluatePauseLimitAsync(session, ct);

        return session.ToDto();
    }

    /// <summary>
    /// Tarea 3.7/3.8 (design.md D6): resuelve un pendiente SIN nota. Deja el
    /// ciclo Incompleto (D7: no cuenta como bloque logrado en rachas/métricas,
    /// aunque conserva el tiempo de foco ya medido) con CompletedAt fechado
    /// como cualquier cierre. Solo válido desde PendienteDeCierre: cualquier
    /// otro estado es conflicto (no hay nada que "cerrar sin nota" en un ciclo
    /// que no está esperando resolución).
    /// </summary>
    public async Task<PomodoroSessionDto> CloseWithoutNoteAsync(Guid id, CancellationToken ct = default)
    {
        var session = await _sessions.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Sesión Pomodoro", id);

        if (session.Status != PomodoroStatus.PendingClosure)
            throw new ConflictException("Solo se puede cerrar sin nota una sesión pendiente de cierre.");

        session.Status = PomodoroStatus.Incomplete;
        session.CompletedAt = DateTime.UtcNow;

        _sessions.Update(session);
        await _unitOfWork.SaveChangesAsync(ct);

        return session.ToDto();
    }

    public async Task<DistractionDto> AddDistractionAsync(
        Guid sessionId, CreateDistractionDto dto, CancellationToken ct = default)
    {
        await _distractionValidator.ValidateAndThrowAsync(dto, ct);

        var session = await _sessions.GetByIdAsync(sessionId, ct)
            ?? throw new NotFoundException("Sesión Pomodoro", sessionId);

        // Confirmacion-feedback-y-pausa-pomodoro: con el estado explícito, "sesión
        // viva" ya no es "CompletedAt nulo" (una Pausada o PendienteDeCierre
        // también tienen CompletedAt nulo, pero NO deben aceptar distracciones
        // nuevas: el usuario no está activamente enfocado en ese momento).
        if (session.Status != PomodoroStatus.InProgress)
            throw new ConflictException("La sesión no está en curso; no admite más distracciones.");

        var distraction = new Distraction
        {
            Id = Guid.NewGuid(),
            PomodoroSessionId = sessionId,
            Text = dto.Text.Trim(),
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

    public async Task<List<JournalEntryDto>> GetJournalAsync(
        Guid subjectId, CancellationToken ct = default)
    {
        if (!await _subjects.ExistsAsync(subjectId, ct))
            throw new NotFoundException("Materia", subjectId);

        return await _journal.ListBySubjectAsync(subjectId, ct);
    }

    public async Task<MarkdownExportDto> GetJournalMarkdownAsync(
        Guid subjectId, CancellationToken ct = default)
    {
        var subject = await _subjects.GetByIdAsync(subjectId, ct)
            ?? throw new NotFoundException("Materia", subjectId);

        var entradas = await _journal.ListBySubjectAsync(subjectId, ct);
        return JournalMarkdownExporter.Generate(subject.Name, entradas);
    }
}
