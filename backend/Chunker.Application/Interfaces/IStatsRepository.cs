using Chunker.Application.DTOs.Stats;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Consultas de AGREGACIÓN (conteos, agrupaciones) para el seguimiento.
/// No encajan en IRepository&lt;T&gt; — no devuelven entidades sino números —
/// así que tienen su propio contrato que Infrastructure implementa con
/// GROUP BY/COUNT en SQL.
/// </summary>
public interface IStatsRepository
{
    Task<StatsDto> GetStatsAsync(DateTime ahoraUtc, CancellationToken ct = default);
}
