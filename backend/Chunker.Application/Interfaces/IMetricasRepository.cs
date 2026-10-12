using Chunker.Application.DTOs.Metricas;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Consultas de la pantalla estimado-vs-real (Fase 8.4). Como `IStatsRepository`,
/// devuelve AGREGADOS (no entidades), así que no encaja en `IRepository&lt;T&gt;`.
/// La suma del tiempo real se hace en SQL, nunca trayendo sesiones a memoria.
/// </summary>
public interface IMetricasRepository
{
    /// <summary>Por tema de la materia: estimación, tiempo real derivado, bloques y logros.</summary>
    Task<List<MetricaTemaDto>> GetPorTemaAsync(Guid subjectId, CancellationToken ct = default);
}
