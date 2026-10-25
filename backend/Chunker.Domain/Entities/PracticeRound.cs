using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Cómo se armó una ronda de práctica (Fase 6.2 / 6.5). NO es solo la forma del
/// alcance: distingue el simulacro normal (agenda SM-2) del Turbo (cram que
/// ignora la agenda). Se guarda como TEXTO en la BD (misma técnica que
/// <see cref="ReminderType"/>): legible y robusto ante reordenamientos.
/// </summary>
public enum RoundMode
{
    /// <summary>Un solo tema, tarjetas en orden de la cola SM-2 (vencidas primero).</summary>
    ByTopic,

    /// <summary>2–3 temas alternados (round-robin), sobre la cola SM-2 (ficha 7, interleaving).</summary>
    Interleaved,

    /// <summary>
    /// Cram controlado pre-evento: TODAS las tarjetas del alcance, ignorando
    /// ProximoRepaso. NUNCA califica SM-2 (ver RoundService): un maratón de
    /// aciertos con todo fresco inflaría los intervalos = ilusión de competencia.
    /// </summary>
    Turbo,

    /// <summary>
    /// Selección a dedo (A1a/A2g, spec practice-card-selection): EXACTAMENTE las tarjetas que el
    /// usuario eligió (materia→nota→tarjeta) o las de una ronda que se repite, barajadas. Como toda
    /// práctica, NO toca la agenda SM-2. Se persiste como "Seleccion".
    /// </summary>
    Selection
}

/// <summary>
/// Resultado del auto-marcado OPCIONAL de una respuesta ("¿la saqué o la fallé?").
/// Es subjetivo y se puede saltar; el juicio "real" lo da Claude fuera del
/// sistema con el markdown exportado (Fase 6.3). Sirve para "repetir solo las
/// falladas" en Turbo (6.5) y para la señal de dominio (6.4).
/// </summary>
public enum RoundResult
{
    Correct,
    Missed
}

/// <summary>
/// Una RONDA de práctica de entrevista (Fase 6.2). Simulacro: se muestra la
/// pregunta, escribes TU respuesta de memoria y recién entonces revelas la
/// oficial (recuerdo activo, pilar 2). Todo queda guardado para exportarlo y
/// pedirle a Claude una evaluación (6.3).
///
/// FUNDAMENTO PEDAGÓGICO: la ronda es simulacro, NO retención. Por eso NO
/// califica SM-2 — el repaso espaciado sigue viviendo en /repaso. Son dos
/// actividades distintas a propósito (ver RoundService).
///
/// El alcance (qué temas entran) se ancla en <see cref="Temas"/> (tabla
/// RondaTema, mismo criterio SetNull que PlanItem: borrar un tema no destruye
/// el historial de la ronda). Las tarjetas elegidas se materializan como filas
/// <see cref="RoundAnswer"/> PENDIENTES al crear la ronda (MiRespuesta null),
/// para poder RETOMAR una ronda a medias sin re-seleccionar (decisión D-32).
/// </summary>
public class PracticeRound : Entity
{
    // Día natural en fecha LOCAL (como el planner): la ronda es un concepto
    // humano en una app que corre en la PC del usuario.
    public DateOnly Date { get; set; }

    public RoundMode Mode { get; set; }

    public DateTime CreatedAt { get; set; }

    // null = ronda ABIERTA/retomable; con valor = cerrada (lista para evaluar).
    public DateTime? ClosedAt { get; set; }

    // Anclas de alcance (1..3 temas). Cascada: borrar la ronda borra sus anclas.
    public ICollection<RoundTopic> Topics { get; set; } = new List<RoundTopic>();

    // El conjunto de tarjetas de la ronda + mis respuestas. Cascada.
    public ICollection<RoundAnswer> Answers { get; set; } = new List<RoundAnswer>();
}
