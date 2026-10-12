using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Plan de estudio de UN día (Fase 5.3, "planner nocturno").
///
/// FUNDAMENTO PEDAGÓGICO (Learning How to Learn — ficha 18, "lista de la noche
/// anterior"): escribir la noche anterior lo que estudiarás mañana cumple dos
/// principios a la vez. (1) LIBERA la memoria de trabajo (ficha 3): las tareas
/// pendientes dejan de "acechar los ~4 huecos" cuando quedan por escrito. (2)
/// Deja trabajar al SUBCONSCIENTE/modo difuso mientras duermes (ficha 15): el
/// cerebro prepara el material durante el sueño. Es el complemento "antes" de
/// la bandeja de distracciones, que cubre el "durante".
///
/// Hay 1 plan por fecha (índice único en Fecha, ver ChunkerDbContext). Fecha es
/// DateOnly: un día natural sin hora ni zona horaria.
/// </summary>
public class PlanDiario : Entity
{
    public DateOnly Fecha { get; set; }

    public DateTime CreatedAt { get; set; }

    // 1..3 ítems (el límite es deliberado, ver PlanItem). Cascada: borrar el
    // plan borra sus ítems.
    public ICollection<PlanItem> Items { get; set; } = new List<PlanItem>();
}
