using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Repositorio específico de planes: consultas con relaciones (ítems + materia
/// + tema) que el repositorio genérico no puede expresar (Include es detalle de EF).
/// </summary>
public interface IPlanRepository : IRepository<PlanDiario>
{
    /// <summary>Plan de una fecha con sus ítems y los nombres de materia/tema (rastreado para editar).</summary>
    Task<PlanDiario?> GetByFechaWithDetailsAsync(DateOnly fecha, CancellationToken ct = default);

    Task<PlanDiario?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default);

    Task<bool> ExistsForFechaAsync(DateOnly fecha, CancellationToken ct = default);
}
