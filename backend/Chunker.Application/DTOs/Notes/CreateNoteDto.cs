namespace Chunker.Application.DTOs.Notes;

/// <summary>
/// Entrada para crear una nota durante la fase de notas del Pomodoro.
/// Título obligatorio y separado del cuerpo (PRD §5.3); metáfora y dificultad
/// opcionales. El cuerpo idealmente se dicta DE MEMORIA (recuerdo activo).
/// </summary>
public record CreateNoteDto(
    Guid TopicId,
    string Titulo,
    string Cuerpo,
    string? Metafora,
    int? Dificultad);
