using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Un cabo suelto anclado a un tema/tarea (Fase 8.3).
///
/// FUNDAMENTO: cerrar un bloque de trabajo casi nunca deja la tarea terminada;
/// deja *descubrimientos* ("falta el índice en esa tabla", "preguntar por el
/// endpoint"). Si viven solo en la cabeza ocupan memoria de trabajo (~4 huecos)
/// y reaparecen como distracción; escritos, se sueltan — misma idea que la
/// bandeja de distracciones, pero PERSISTENTE entre sesiones. En la apertura
/// del siguiente bloque son la semilla natural del objetivo.
///
/// NO es un gestor de tareas: sin fechas límite, sin prioridades, sin
/// asignados. Solo texto, abierto o resuelto.
///
/// Relaciones:
/// - <see cref="TopicId"/>: CASCADA. Un pendiente es un sub-ítem de su tarea;
///   si la tarea muere, no tiene sentido conservarlo (a diferencia de las
///   anclas de PlanItem/RondaTema, que son referencias, no pertenencia).
/// - <see cref="CreatedInSessionId"/>: SetNull. Traza de en qué bloque nació;
///   si esa sesión desapareciera, el pendiente sobrevive sin su procedencia.
/// </summary>
public class ActionItem : Entity
{
    public Guid TopicId { get; set; }
    public Topic? Topic { get; set; }

    public string Text { get; set; } = string.Empty;

    // Nullable para permitir SetNull (y porque puede crearse fuera de sesión,
    // desde la Biblioteca).
    public Guid? CreatedInSessionId { get; set; }
    public PomodoroSession? CreatedInSession { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>null = abierto; con fecha = resuelto.</summary>
    public DateTime? ResolvedAt { get; set; }
}
