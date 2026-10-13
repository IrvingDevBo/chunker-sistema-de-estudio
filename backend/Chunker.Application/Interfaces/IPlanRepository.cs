using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Repositorio específico de planes: consultas con relaciones (ítems + materia
/// + tema) que el repositorio genérico no puede expresar (Include es detalle de EF).
/// </summary>
public interface IPlanRepository : IRepository<DailyPlan>
{
    /// <summary>Plan de una fecha con sus ítems y los nombres de materia/tema (rastreado para editar).</summary>
    Task<DailyPlan?> GetByDateWithDetailsAsync(DateOnly fecha, CancellationToken ct = default);

    Task<DailyPlan?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default);

    Task<bool> ExistsForDateAsync(DateOnly fecha, CancellationToken ct = default);
}
