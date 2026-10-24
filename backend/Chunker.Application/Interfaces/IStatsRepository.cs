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
    /// <param name="zone">Zona del usuario para decidir qué es "hoy". Null = la de la máquina.</param>
    Task<StatsDto> GetStatsAsync(DateTime nowUtc, TimeZoneInfo? zone = null, CancellationToken ct = default);
}
