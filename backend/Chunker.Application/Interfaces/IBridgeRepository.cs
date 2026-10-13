using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Consultas del puente (Fase 10). Son AGREGADOS y proyecciones, no entidades,
/// así que viven en su propio contrato (igual que IStatsRepository/IMetricsRepository).
///
/// ⚠️ Todas reciben el rango ya convertido a UTC por el servicio: la traducción
/// "día local → instantes UTC" se hace UNA vez y arriba, no en cada consulta.
/// </summary>
public interface IBridgeRepository
{
    /// <summary>Sesiones del rango, con su materia, para armar la evidencia del día.</summary>
    Task<List<DaySession>> GetSessionsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// <summary>Calificaciones registradas en el rango (para el desglose por resultado).</summary>
    Task<Dictionary<string, int>> GetGradesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// <summary>Pendientes resueltos DENTRO del rango; abiertos es el total actual.</summary>
    Task<(int Resolved, int Open)> GetActionItemsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// <summary>Rondas de práctica cerradas en el rango.</summary>
    Task<int> GetClosedRoundsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// <summary>
    /// Fase 10 §4.6: las últimas N calificaciones con su hora, ascendente. La
    /// diferencia entre consecutivas es lo que costó cada tarjeta.
    /// </summary>
    Task<List<DateTime>> GetReviewLogDatesAsync(int cuantas, CancellationToken ct = default);

    /// <summary>Pendientes abiertos agrupados por tema, con su contexto.</summary>
    Task<List<ActionItemsByTopic>> GetActionItemsByTopicAsync(CancellationToken ct = default);

    /// <summary>Temas de materias de tipo Trabajo con estimación y su tiempo real derivado.</summary>
    Task<List<TopicEstimate>> GetWorkEstimatesAsync(CancellationToken ct = default);
}

/// <summary>Una sesión del día con lo mínimo para agregarla por materia.</summary>
public record DaySession(
    Guid SubjectId,
    string Subject,
    SubjectType SubjectType,
    bool Completed,
    int FocusMinutes,
    int NotesMinutes,
    bool? Achieved,
    string? Goal);

/// <summary>Cuántos cabos sueltos abiertos tiene un tema, y de qué materia es.</summary>
public record ActionItemsByTopic(
    Guid TopicId, string Topic, Guid SubjectId, string Subject, SubjectType SubjectType,
    int Open, string FirstText);

/// <summary>Estimación de una tarea de trabajo frente a lo ya consumido.</summary>
public record TopicEstimate(
    Guid TopicId, string Topic, Guid SubjectId, string Subject,
    int EstimatedMin, int ActualMin);
