using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Consultas del puente (Fase 10). Son AGREGADOS y proyecciones, no entidades,
/// así que viven en su propio contrato (igual que IStatsRepository/IMetricasRepository).
///
/// ⚠️ Todas reciben el rango ya convertido a UTC por el servicio: la traducción
/// "día local → instantes UTC" se hace UNA vez y arriba, no en cada consulta.
/// </summary>
public interface IPuenteRepository
{
    /// <summary>Sesiones del rango, con su materia, para armar la evidencia del día.</summary>
    Task<List<SesionDelDia>> GetSesionesAsync(DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default);

    /// <summary>Calificaciones registradas en el rango (para el desglose por resultado).</summary>
    Task<Dictionary<string, int>> GetCalificacionesAsync(DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default);

    /// <summary>Pendientes resueltos DENTRO del rango; abiertos es el total actual.</summary>
    Task<(int Resueltos, int Abiertos)> GetPendientesAsync(DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default);

    /// <summary>Rondas de práctica cerradas en el rango.</summary>
    Task<int> GetRondasCerradasAsync(DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default);

    /// <summary>
    /// Fase 10 §4.6: las últimas N calificaciones con su hora, ascendente. La
    /// diferencia entre consecutivas es lo que costó cada tarjeta.
    /// </summary>
    Task<List<DateTime>> GetFechasReviewLogAsync(int cuantas, CancellationToken ct = default);

    /// <summary>Pendientes abiertos agrupados por tema, con su contexto.</summary>
    Task<List<PendientesPorTema>> GetPendientesPorTemaAsync(CancellationToken ct = default);

    /// <summary>Temas de materias de tipo Trabajo con estimación y su tiempo real derivado.</summary>
    Task<List<EstimacionTema>> GetEstimacionesTrabajoAsync(CancellationToken ct = default);
}

/// <summary>Una sesión del día con lo mínimo para agregarla por materia.</summary>
public record SesionDelDia(
    Guid SubjectId,
    string Materia,
    TipoMateria TipoMateria,
    bool Completada,
    int MinutosFoco,
    int MinutosNotas,
    bool? Logrado,
    string? Objetivo);

/// <summary>Cuántos cabos sueltos abiertos tiene un tema, y de qué materia es.</summary>
public record PendientesPorTema(
    Guid TopicId, string Tema, Guid SubjectId, string Materia, TipoMateria TipoMateria,
    int Abiertos, string PrimerTexto);

/// <summary>Estimación de una tarea de trabajo frente a lo ya consumido.</summary>
public record EstimacionTema(
    Guid TopicId, string Tema, Guid SubjectId, string Materia,
    int EstimadoMin, int RealMin);
