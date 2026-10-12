using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Cómo se armó una ronda de práctica (Fase 6.2 / 6.5). NO es solo la forma del
/// alcance: distingue el simulacro normal (agenda SM-2) del Turbo (cram que
/// ignora la agenda). Se guarda como TEXTO en la BD (misma técnica que
/// <see cref="TipoRecordatorio"/>): legible y robusto ante reordenamientos.
/// </summary>
public enum ModoRonda
{
    /// <summary>Un solo tema, tarjetas en orden de la cola SM-2 (vencidas primero).</summary>
    PorTema,

    /// <summary>2–3 temas alternados (round-robin), sobre la cola SM-2 (ficha 7, interleaving).</summary>
    Intercalada,

    /// <summary>
    /// Cram controlado pre-evento: TODAS las tarjetas del alcance, ignorando
    /// ProximoRepaso. NUNCA califica SM-2 (ver RondaService): un maratón de
    /// aciertos con todo fresco inflaría los intervalos = ilusión de competencia.
    /// </summary>
    Turbo
}

/// <summary>
/// Resultado del auto-marcado OPCIONAL de una respuesta ("¿la saqué o la fallé?").
/// Es subjetivo y se puede saltar; el juicio "real" lo da Claude fuera del
/// sistema con el markdown exportado (Fase 6.3). Sirve para "repetir solo las
/// falladas" en Turbo (6.5) y para la señal de dominio (6.4).
/// </summary>
public enum ResultadoRonda
{
    Saque,
    Falle
}

/// <summary>
/// Una RONDA de práctica de entrevista (Fase 6.2). Simulacro: se muestra la
/// pregunta, escribes TU respuesta de memoria y recién entonces revelas la
/// oficial (recuerdo activo, pilar 2). Todo queda guardado para exportarlo y
/// pedirle a Claude una evaluación (6.3).
///
/// FUNDAMENTO PEDAGÓGICO: la ronda es simulacro, NO retención. Por eso NO
/// califica SM-2 — el repaso espaciado sigue viviendo en /repaso. Son dos
/// actividades distintas a propósito (ver RondaService).
///
/// El alcance (qué temas entran) se ancla en <see cref="Temas"/> (tabla
/// RondaTema, mismo criterio SetNull que PlanItem: borrar un tema no destruye
/// el historial de la ronda). Las tarjetas elegidas se materializan como filas
/// <see cref="RespuestaRonda"/> PENDIENTES al crear la ronda (MiRespuesta null),
/// para poder RETOMAR una ronda a medias sin re-seleccionar (decisión D-32).
/// </summary>
public class RondaPractica : Entity
{
    // Día natural en fecha LOCAL (como el planner): la ronda es un concepto
    // humano en una app que corre en la PC del usuario.
    public DateOnly Fecha { get; set; }

    public ModoRonda Modo { get; set; }

    public DateTime CreatedAt { get; set; }

    // null = ronda ABIERTA/retomable; con valor = cerrada (lista para evaluar).
    public DateTime? CerradaAt { get; set; }

    // Anclas de alcance (1..3 temas). Cascada: borrar la ronda borra sus anclas.
    public ICollection<RondaTema> Temas { get; set; } = new List<RondaTema>();

    // El conjunto de tarjetas de la ronda + mis respuestas. Cascada.
    public ICollection<RespuestaRonda> Respuestas { get; set; } = new List<RespuestaRonda>();
}
