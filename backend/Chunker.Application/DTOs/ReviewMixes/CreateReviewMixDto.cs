namespace Chunker.Application.DTOs.ReviewMixes;

/// <summary>
/// Entrada para guardar una mezcla de materias (tarea 4.3, change datos-por-materia-y-mezcla-de-repaso).
/// <paramref name="Name"/> es el nombre que el usuario le pone ("Programación").
/// <paramref name="SubjectIds"/> son las materias de la ELECCIÓN; la mezcla no guarda progreso.
/// </summary>
public record CreateReviewMixDto(string Name, IReadOnlyList<Guid> SubjectIds);
