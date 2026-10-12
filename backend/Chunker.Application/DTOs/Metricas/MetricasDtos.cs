namespace Chunker.Application.DTOs.Metricas;

/// <summary>
/// Una fila de la pantalla de métricas (Fase 8.4): un tema/tarea con su
/// estimación y su tiempo REAL derivado.
///
/// - <paramref name="EstimadoMin"/>: null = el tema no se ha estimado (se lista aparte).
/// - <paramref name="RealMin"/>: suma del FOCO de las sesiones completadas
///   (el tiempo de notas/cierre NO cuenta: la métrica es foco).
/// - <paramref name="Logrados"/>: bloques cerrados con "sí lo logré" (modo Trabajo).
/// </summary>
public record MetricaTemaDto(
    Guid TemaId,
    string Nombre,
    int? EstimadoMin,
    int RealMin,
    int Bloques,
    int Logrados);

/// <summary>
/// Métricas de una materia/proyecto completo. Los totales son DERIVADOS
/// (suma de los temas): la estimación del curso/proyecto no se almacena.
/// </summary>
public record MetricasDto(
    Guid SubjectId,
    string SubjectNombre,
    string Tipo,
    int TotalEstimadoMin,
    int TotalRealMin,
    int TotalBloques,
    int TotalLogrados,
    List<MetricaTemaDto> Temas);
