using Chunker.Application.DTOs.Notes;
using Chunker.Application.DTOs.Pomodoros;

namespace Chunker.Application.Services;

/// <summary>
/// Casos de uso del ciclo Pomodoro: iniciar, completar y descargar
/// distracciones. El TIMER vive en el frontend (es interacción de UI);
/// el backend solo registra los hechos: cuándo empezó, cuándo terminó,
/// qué pensamientos intrusos hubo.
/// </summary>
public interface IPomodoroService
{
    Task<PomodoroSessionDto> StartAsync(StartPomodoroDto dto, CancellationToken ct = default);

    /// <summary>Cierra el ciclo. Fase 7.3: acepta las duraciones reales medidas (opcionales).</summary>
    Task<PomodoroSessionDto> CompleteAsync(Guid id, CompletePomodoroDto? dto = null, CancellationToken ct = default);

    /// <summary>Fase 7.4: descanso sugerido (tabla Flowtime) para los segundos trabajados.</summary>
    SuggestedBreakDto CalculateBreak(int workedSec);

    /// <summary>
    /// Tarea 3.3/3.4 (design.md D3/D6): pausa un ciclo EnCurso (guarda PausedAt
    /// con el reloj del servidor). Solo válido si el ciclo está EnCurso.
    /// </summary>
    Task<PomodoroSessionDto> PauseAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Tarea 3.3/3.4 (design.md D3/D6): reanuda un ciclo Pausado. Si ya pasó
    /// más de <see cref="PomodoroLimits.PauseLimitMinutes"/> desde PausedAt, el
    /// ciclo NO vuelve a EnCurso: pasa a PendienteDeCierre (el límite se evalúa
    /// contra el reloj del servidor, no el del cliente).
    /// </summary>
    Task<PomodoroSessionDto> ResumeAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Tarea 3.5/3.6 (design.md D4/D6): salida de EMERGENCIA. Termina un ciclo
    /// "vivo" (EnCurso o Pausado) y lo deja PendienteDeCierre, SIN perder el
    /// tiempo de foco ya hecho (no toca ActualFocusSec: esa cuenta es del
    /// frontend). Distinta de Cancelar (destructiva) y de Pausar (reanudable
    /// con límite). Un ciclo ya cerrado (PendienteDeCierre/Completo/Incompleto/
    /// Cancelado) no se puede volver a terminar: es 409.
    /// </summary>
    Task<PomodoroSessionDto> TerminateAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// G4 (design.md D3): cancelar el foco lo cierra EN EL SERVIDOR. Pasa un ciclo
    /// vivo (EnCurso o Pausado) a Cancelado; no es reanudable y no entra a las
    /// estadísticas ni a "pendiente". Cualquier otro estado es 409. Es la acción
    /// destructiva que <see cref="TerminateAsync"/> no es.
    /// </summary>
    Task<PomodoroSessionDto> CancelAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Tarea 3.5/3.6 (design.md D3): evalúa el límite de pausa AL CONSULTAR,
    /// no solo cuando el usuario pulsa "reanudar". Si la sesión está Pausada y
    /// ya pasó más de <see cref="PomodoroLimits.PauseLimitMinutes"/> desde
    /// PausedAt, la pasa a PendienteDeCierre y persiste el cambio. Reusable por
    /// GET /pomodoros/pendiente (tarea 3.7/3.8): centraliza "al volver a
    /// estudiar, el servidor manda" (design.md D5) en un solo lugar.
    /// </summary>
    Task<PomodoroSessionDto> EvaluatePauseLimitAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Tarea 3.7/3.8 (design.md D5/D6): el ciclo ACTIVO del usuario (EnCurso,
    /// Pausado o PendienteDeCierre), el más reciente si hubiera más de uno, o
    /// null si no hay ninguno. Antes de devolver una sesión Pausada, reevalúa
    /// el límite de pausa (<see cref="EvaluatePauseLimitAsync(Guid, CancellationToken)"/>)
    /// para que una pausa ya vencida aparezca como PendienteDeCierre y no como
    /// un Pausado desactualizado — es el mismo "el servidor manda" de D5 que ya
    /// usan pause/resume/terminate, aplicado a la consulta que hace `/estudiar`
    /// al entrar.
    /// </summary>
    Task<PomodoroSessionDto?> GetPendingAsync(CancellationToken ct = default);

    /// <summary>
    /// Tarea 3.7/3.8 (design.md D6): resuelve un PendienteDeCierre SIN crear
    /// nota — el camino "cerrar sin nota" del Requirement "Resolución
    /// obligatoria". Deja el ciclo Incompleto (D7: no cuenta como bloque
    /// logrado) con CompletedAt fechado igual que cualquier cierre. Solo
    /// válido si el estado es PendienteDeCierre (409 en cualquier otro caso).
    /// </summary>
    Task<PomodoroSessionDto> CloseWithoutNoteAsync(Guid id, CancellationToken ct = default);

    Task<DistractionDto> AddDistractionAsync(Guid sessionId, CreateDistractionDto dto, CancellationToken ct = default);
    Task<List<DistractionDto>> GetDistractionsAsync(Guid sessionId, CancellationToken ct = default);

    /// <summary>
    /// Fase 12.3: entradas de bitácora de una materia, más recientes primero.
    /// Funciona igual para Estudio y para Trabajo: el filtro por SubjectId es lo
    /// que garantiza por construcción que las dos no se mezclen (D-96).
    /// </summary>
    Task<List<JournalEntryDto>> GetJournalAsync(Guid subjectId, CancellationToken ct = default);

    /// <summary>Fase 12.3: la misma bitácora como UN documento markdown.</summary>
    Task<MarkdownExportDto> GetJournalMarkdownAsync(Guid subjectId, CancellationToken ct = default);
}
