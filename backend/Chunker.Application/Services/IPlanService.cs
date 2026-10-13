using Chunker.Application.DTOs.Plans;

namespace Chunker.Application.Services;

/// <summary>Casos de uso del planner nocturno (PRD Fase 5.3).</summary>
public interface IPlanService
{
    /// <summary>Plan de HOY (fecha local del equipo); null si aún no se creó.</summary>
    Task<DailyPlanDto?> GetTodayAsync(CancellationToken ct = default);

    /// <summary>Plan de una fecha concreta; null si no existe.</summary>
    Task<DailyPlanDto?> GetByDateAsync(DateOnly fecha, CancellationToken ct = default);

    Task<DailyPlanDto> CreateAsync(CreatePlanDto dto, CancellationToken ct = default);
    Task<DailyPlanDto> UpdateAsync(Guid id, UpdatePlanDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
