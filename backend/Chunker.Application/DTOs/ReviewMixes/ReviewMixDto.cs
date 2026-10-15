namespace Chunker.Application.DTOs.ReviewMixes;

/// <summary>
/// Salida de una mezcla guardada: su nombre y los ids de las materias que incluye.
/// Se devuelve como lista de ids (no como objetos Subject) para que la mezcla sea un preset liviano:
/// el hub ya tiene las materias por <c>GET /subjects</c>.
/// </summary>
public record ReviewMixDto(Guid Id, string Name, IReadOnlyList<Guid> SubjectIds);
