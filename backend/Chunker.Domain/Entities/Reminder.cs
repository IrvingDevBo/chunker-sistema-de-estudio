using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Tipo de señal de hábito (PRD Fase 5.2). El curso enseña el modelo
/// señal → rutina → recompensa → creencia (ficha 13): el TIEMPO es una señal
/// (cue) excelente. Hoy Chunker solo tenía la recompensa (rachas); esto añade
/// la señal que faltaba.
/// </summary>
public enum ReminderType
{
    /// <summary>Repaso antes de dormir (ficha 15: consolida durante el sueño).</summary>
    NightReview,

    /// <summary>"Es tu hora de estudiar": convierte una hora fija en cue diario.</summary>
    DailySession
}

/// <summary>
/// Un recordatorio a una hora fija. Hay a lo sumo UNO por tipo (índice único),
/// así que el usuario configura "mi hora de repaso nocturno" y "mi hora de
/// sesión diaria". Hora es TimeOnly en hora LOCAL del usuario (misma razón que
/// el planner: app local en su PC).
/// </summary>
public class Reminder : Entity
{
    public ReminderType Type { get; set; }

    public TimeOnly Time { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
}
