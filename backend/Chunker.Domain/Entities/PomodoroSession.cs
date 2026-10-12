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
public enum ModoSesion
{
    Temporizador,
    Cronometro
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
    public int FaseFocoMin { get; set; }
    public int FaseNotasMin { get; set; }
    public int FaseSinPantallaMin { get; set; }

    // Fase 7.1: cómo se cronometró. Las sesiones históricas quedan en
    // Temporizador (default del enum), que es lo que realmente eran.
    public ModoSesion Modo { get; set; }

    // Fase 7.3: duraciones REALES medidas por el frontend, en segundos.
    // Nullable: las sesiones anteriores a la Fase 7 no las tienen (sin backfill).
    public int? FocoRealSeg { get; set; }
    public int? NotasRealSeg { get; set; }

    // ---- Fase 8: campos del MODO TRABAJO (todos nullable) ----
    // null = sesión de estudio, o sesión de trabajo abandonada antes del cierre.
    // Las sesiones de estudio no los usan: el mismo registro sirve a los dos
    // modos sin duplicar entidad.

    /// <summary>Qué me comprometo a terminar en este bloque (intención de implementación).</summary>
    public string? Objetivo { get; set; }

    /// <summary>Cuánto CREO que tomará, en minutos. Se contrasta con FocoRealSeg.</summary>
    public int? EstimadoMin { get; set; }

    /// <summary>¿Se logró el objetivo? Lo responde el usuario al cerrar (anti-ilusión de ejecución).</summary>
    public bool? Logrado { get; set; }

    /// <summary>Qué se hizo/encontró en el bloque. Opcional.</summary>
    public string? Bitacora { get; set; }

    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    // Bandeja de distracciones: pensamientos intrusos anotados durante el foco
    // para descargar la working memory (técnica 11 del curso).
    public ICollection<Distraction> Distractions { get; set; } = new List<Distraction>();
}
