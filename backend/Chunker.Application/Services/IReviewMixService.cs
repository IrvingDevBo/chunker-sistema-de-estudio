using Chunker.Application.DTOs.ReviewMixes;

namespace Chunker.Application.Services;

/// <summary>
/// Casos de uso de las mezclas guardadas: crear (nombre + materias), listar y borrar.
/// Editar no existe en v1: editar = borrar y recrear (design.md, D5).
/// </summary>
public interface IReviewMixService
{
    Task<ReviewMixDto> CreateAsync(CreateReviewMixDto dto, CancellationToken ct = default);
    Task<List<ReviewMixDto>> ListAsync(CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
