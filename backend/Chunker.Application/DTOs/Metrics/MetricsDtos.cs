namespace Chunker.Application.DTOs.Metrics;

/// <summary>
/// Una fila de la pantalla de métricas (Fase 8.4): un tema/tarea con su
/// estimación y su tiempo REAL derivado.
///
/// - <paramref name="EstimatedMin"/>: null = el tema no se ha estimado (se lista aparte).
/// - <paramref name="ActualMin"/>: suma del FOCO de las sesiones completadas
///   (el tiempo de notas/cierre NO cuenta: la métrica es foco).
/// - <paramref name="Achieved"/>: bloques cerrados con "sí lo logré" (modo Trabajo).
/// </summary>
public record TopicMetricDto(
    Guid TopicId,
    string Name,
    int? EstimatedMin,
    int ActualMin,
    int Blocks,
    int Achieved);

/// <summary>
/// Métricas de una materia/proyecto completo. Los totales son DERIVADOS
/// (suma de los temas): la estimación del curso/proyecto no se almacena.
/// </summary>
public record MetricsDto(
    Guid SubjectId,
    string SubjectName,
    string Type,
    int TotalEstimatedMin,
    int TotalActualMin,
    int TotalBlocks,
    int TotalAchieved,
    List<TopicMetricDto> Topics);
