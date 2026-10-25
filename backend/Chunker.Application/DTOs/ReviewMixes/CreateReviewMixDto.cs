namespace Chunker.Application.DTOs.ReviewMixes;

/// <summary>
/// Entrada para guardar una mezcla (tarea 4.3 / A1b). <paramref name="Name"/> es el nombre que el
/// usuario le pone. Una mezcla es de MATERIAS (<paramref name="SubjectIds"/>) XOR de TEMAS
/// (<paramref name="TopicIds"/>): exactamente una de las dos listas lleva ids (lo valida el validador).
/// </summary>
public record CreateReviewMixDto(
    string Name,
    IReadOnlyList<Guid>? SubjectIds = null,
    IReadOnlyList<Guid>? TopicIds = null);
