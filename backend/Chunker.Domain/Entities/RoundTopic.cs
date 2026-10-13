using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Ancla de alcance de una ronda: "esta ronda cubría el tema X" (Fase 6.2).
///
/// El TopicId es OPCIONAL con SetNull (no Cascade), mismo criterio que las
/// anclas de PlanItem: si borras el tema, la ronda histórica NO desaparece —
/// solo pierde la referencia. Reorganizar el conocimiento no debe destruir el
/// registro de que practicaste.
/// </summary>
public class RoundTopic : Entity
{
    public Guid PracticeRoundId { get; set; }
    public PracticeRound? PracticeRound { get; set; }

    // Nullable para permitir SetNull al borrar el tema (ver ChunkerDbContext).
    public Guid? TopicId { get; set; }
    public Topic? Topic { get; set; }
}
