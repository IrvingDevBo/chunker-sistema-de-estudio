using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Cómo se cronometró la sesión (Fase 7.1). Los DOS modos conviven a propósito:
///
/// - <b>Temporizador</b>: el ciclo fijo 25/5/3. Sigue siendo la mejor herramienta
///   ANTI-PROCRASTINACIÓN — los 25 minutos existen para *arrancar*.
/// - <b>Cronometro</b> (técnica Flowtime): foco de duración libre, se termina a
///   mano. Para cuando YA hay tracción: cortar el flow a los 25 min exactos
///   contradice el objetivo. Acumula menos fatiga en tareas largas.
///
/// Se guarda como TEXTO (misma técnica que TipoRecordatorio/ModoRonda).
/// </summary>
public enum SessionMode
{
    Timer,
    Stopwatch
}

/// <summary>
/// CONCEPTO: estado EXPLÍCITO del ciclo Pomodoro (tarea 3.1/3.2, design.md D1).
/// Hasta ahora el estado se INFERÍA de <see cref="PomodoroSession.CompletedAt"/>
/// (nulo = abierta, con fecha = completa), lo que no alcanza para distinguir
/// "en curso", "pausada" y "pendiente de que el usuario decida si fue completa
/// o no" — los tres nuevos estados que habilitan pausar/retomar y el cierre con
/// confirmación. POR QUÉ un campo propio y no seguir infiriendo: el estado es
/// ahora un dato de primera clase que otras reglas (pausar, cancelar) necesitan
/// LEER y ESCRIBIR directamente, no derivar de combinaciones de otros campos.
/// Se guarda como TEXTO en español (misma técnica que SessionMode/RoundMode,
/// ver EnumPersistence) para no acoplar la BD al nombre del miembro en inglés.
/// </summary>
public enum PomodoroStatus
{
    /// <summary>EnCurso: el ciclo está corriendo (foco, notas o sin pantalla).</summary>
    InProgress,
    /// <summary>Pausado: el usuario cortó el cronómetro a mitad de camino.</summary>
    Paused,
    /// <summary>PendienteDeCierre: terminó el tiempo y falta que el usuario confirme si fue completa.</summary>
    PendingClosure,
    /// <summary>Completo: el usuario confirmó que el ciclo se cumplió.</summary>
    Complete,
    /// <summary>Incompleto: el usuario confirmó que el ciclo NO se cumplió.</summary>
    Incomplete,
    /// <summary>Cancelado: se abandonó antes de llegar al cierre.</summary>
    Cancelled
}

/// <summary>
/// Registro de UN ciclo Pomodoro (PRD §5.2): qué se estudió, con qué duraciones
/// y cuándo. Las duraciones se GUARDAN en la sesión (no solo en la config del
/// usuario) porque son configurables: si mañana cambias 25→30 min, el
/// histórico debe seguir diciendo la verdad de cada sesión pasada.
/// CompletedAt null = sesión abandonada a medias; con fecha = ciclo completo
/// (foco + notas + sin pantalla). Esa distinción alimentará las rachas y
/// estadísticas de la Fase 4.
/// </summary>
public class PomodoroSession : Entity
{
    public Guid SubjectId { get; set; }
    public Subject? Subject { get; set; }

    public Guid TopicId { get; set; }
    public Topic? Topic { get; set; }

    // Duraciones en minutos de cada fase del ciclo (defaults del PRD: 25/5/3).
    // OJO (Fase 7): estas siguen siendo la CONFIGURACIÓN PLANEADA, no lo que
    // realmente duró. En modo Cronometro pueden ir en 0 (no hay plan de foco).
    public int FocusPhaseMin { get; set; }
    public int NotesPhaseMin { get; set; }
    public int OffScreenPhaseMin { get; set; }

    // Fase 7.1: cómo se cronometró. Las sesiones históricas quedan en
    // Temporizador (default del enum), que es lo que realmente eran.
    public SessionMode Mode { get; set; }

    // Tarea 3.1/3.2: estado explícito (ver PomodoroStatus arriba). Una sesión
    // nueva nace EnCurso — lo pone PomodoroService.StartAsync, no el default
    // del enum, para que quede explícito en el flujo de creación.
    public PomodoroStatus Status { get; set; }

    // Marca de cuándo se pausó. Nullable: solo tiene valor mientras Status es
    // Paused (o como traza de la última pausa); no reemplaza a CompletedAt.
    public DateTime? PausedAt { get; set; }

    // Fase 7.3: duraciones REALES medidas por el frontend, en segundos.
    // Nullable: las sesiones anteriores a la Fase 7 no las tienen (sin backfill).
    public int? ActualFocusSec { get; set; }
    public int? ActualNotesSec { get; set; }

    // ---- Fase 8: campos del MODO TRABAJO (todos nullable) ----
    // null = sesión de estudio, o sesión de trabajo abandonada antes del cierre.
    // Las sesiones de estudio no los usan: el mismo registro sirve a los dos
    // modos sin duplicar entidad.

    /// <summary>Qué me comprometo a terminar en este bloque (intención de implementación).</summary>
    public string? Goal { get; set; }

    /// <summary>Cuánto CREO que tomará, en minutos. Se contrasta con FocoRealSeg.</summary>
    public int? EstimatedMin { get; set; }

    /// <summary>¿Se logró el objetivo? Lo responde el usuario al cerrar (anti-ilusión de ejecución).</summary>
    public bool? Achieved { get; set; }

    /// <summary>Qué se hizo/encontró en el bloque. Opcional.</summary>
    public string? Journal { get; set; }

    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    // Bandeja de distracciones: pensamientos intrusos anotados durante el foco
    // para descargar la working memory (técnica 11 del curso).
    public ICollection<Distraction> Distractions { get; set; } = new List<Distraction>();
}
