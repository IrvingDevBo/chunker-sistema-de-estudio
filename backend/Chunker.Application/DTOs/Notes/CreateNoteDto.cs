namespace Chunker.Application.DTOs.Notes;

/// <summary>
/// Entrada para crear una nota durante la fase de notas del Pomodoro.
/// Título obligatorio y separado del cuerpo (PRD §5.3); metáfora y dificultad
/// opcionales. El cuerpo idealmente se dicta DE MEMORIA (recuerdo activo).
/// </summary>
/// <summary>
/// <paramref name="PomodoroSessionId"/> (change note-pomodoro-origin): opcional, al final y con default
/// para no romper a quienes ya construían este record posicionalmente. Solo lo manda la fase de notas del
/// pomodoro (<c>NotesPhase.tsx</c>); las demás vías de creación lo omiten y quedan sin origen.
/// </summary>
public record CreateNoteDto(
    Guid TopicId,
    string Title,
    string Body,
    string? Metaphor,
    int? Difficulty,
    Guid? PomodoroSessionId = null);
