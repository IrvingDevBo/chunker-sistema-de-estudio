using Chunker.Application.DTOs.Subjects;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Consultas de AGREGADOS por materia (repasos vencidos, próximo repaso, última
/// actividad). Como <see cref="IStatsRepository"/>, no devuelve entidades sino
/// números, así que no encaja en <c>IRepository&lt;T&gt;</c>. Infrastructure lo
/// implementa con GROUP BY en SQL.
/// </summary>
public interface ISubjectRepository
{
    /// <summary>
    /// Un agregado por CADA materia (aunque no tenga tarjetas ni pomodoros: en ese
    /// caso ReviewsDue = 0 y las fechas son nulas).
    /// </summary>
    Task<IReadOnlyList<SubjectAggregate>> GetAggregatesAsync(DateTime nowUtc, CancellationToken ct = default);
}
