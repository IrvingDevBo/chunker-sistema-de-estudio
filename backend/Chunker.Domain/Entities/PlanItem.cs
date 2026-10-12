using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Un ítem del plan diario: algo que estudiar mañana.
///
/// FUNDAMENTO PEDAGÓGICO: el plan se limita a 1–3 ítems A PROPÓSITO (validado
/// en el servicio y en la UI). La memoria de trabajo sostiene ~4 elementos
/// (ficha 3 del curso); una lista corta es realista y evita el sobre-plan que
/// genera culpa y procrastinación ("proceso, no producto", ficha 14).
///
/// El ítem tiene SIEMPRE un Texto libre, y OPCIONALMENTE se ancla a una materia
/// y/o tema real. Cuando está anclado a un tema, el tablero ofrece un acceso
/// directo para saltar a ese tema en la Biblioteca. Las FKs son SetNull (ver
/// ChunkerDbContext): si borras la materia/tema, el ítem NO desaparece —
/// conserva su texto y solo pierde el ancla (no se destruye planificación por
/// reorganizar el conocimiento).
/// </summary>
public class PlanItem : Entity
{
    public Guid PlanDiarioId { get; set; }
    public PlanDiario? PlanDiario { get; set; }

    public string Texto { get; set; } = string.Empty;

    // Anclas opcionales a la jerarquía del chunking.
    public Guid? SubjectId { get; set; }
    public Subject? Subject { get; set; }

    public Guid? TopicId { get; set; }
    public Topic? Topic { get; set; }
}
