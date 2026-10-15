using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Repositorio específico de videos: suma a <see cref="IRepository{T}"/> la consulta "videos de una materia".
/// POR QUÉ no alcanza el genérico: el filtro necesita atravesar la relación N:N
/// <c>VideoReference ↔ Note</c> y luego <c>Note → Topic → Subject</c>. Con <c>ListAsync(predicate)</c> se
/// podría expresar, pero dejar la cadena de navegación encapsulada en un método con nombre lo hace legible
/// y evita que el servicio conozca la forma del grafo de tablas.
/// </summary>
public interface IVideoRepository : IRepository<VideoReference>
{
    /// <summary>
    /// Videos con AL MENOS una nota de la materia (nota → tema → materia). Un video asociado a notas de
    /// varias materias aparece en cada una de ellas.
    /// </summary>
    Task<List<VideoReference>> ListBySubjectAsync(Guid subjectId, CancellationToken ct = default);
}
