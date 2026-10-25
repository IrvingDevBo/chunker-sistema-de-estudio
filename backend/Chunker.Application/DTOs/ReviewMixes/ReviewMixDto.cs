namespace Chunker.Application.DTOs.ReviewMixes;

/// <summary>Un tema dentro de una mezcla de temas, con la materia a la que pertenece (A1b).</summary>
public record ReviewMixTopicDto(Guid TopicId, string TopicName, string SubjectName);

/// <summary>
/// Salida de una mezcla guardada: su nombre, los ids de materias (si es de materias) y sus temas con la
/// materia de cada uno (si es de temas). Una mezcla tiene solo una de las dos poblada.
/// </summary>
public record ReviewMixDto(
    Guid Id,
    string Name,
    IReadOnlyList<Guid> SubjectIds,
    IReadOnlyList<ReviewMixTopicDto> Topics);
