using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Repositorio específico de mezclas: suma a <see cref="IRepository{T}"/> la lectura con sus materias.
/// POR QUÉ no alcanza el genérico: <c>GetAllAsync</c> no incluye la tabla puente, y listar una mezcla
/// sin sus materias no sirve para el caso de uso ("listar: nombre y materias").
/// </summary>
public interface IReviewMixRepository : IRepository<ReviewMix>
{
    /// <summary>Todas las mezclas (ordenadas por nombre) con sus materias y sus temas (con su materia) cargados.</summary>
    Task<List<ReviewMix>> ListWithSubjectsAsync(CancellationToken ct = default);

    /// <summary>Una mezcla con sus materias y sus temas (con su materia) cargados, o null.</summary>
    Task<ReviewMix?> GetWithDetailsAsync(Guid id, CancellationToken ct = default);
}
