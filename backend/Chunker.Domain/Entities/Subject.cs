using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Para qué se usa una materia (Fase 8.1). El TIPO decide el flujo del ciclo:
///
/// - <b>Estudio</b> (default): adquisición de conocimiento. Ciclo LHTL de
///   siempre — foco → notas de memoria (recuerdo activo) → modo difuso.
/// - <b>Trabajo</b>: desempeño sobre un proyecto. Mismo timer, pero el ciclo
///   abre declarando OBJETIVO + ESTIMACIÓN (intención de implementación) y
///   cierra con bitácora y pendientes (cierre de ciclos), no con una nota.
///
/// En la UI una materia de Trabajo se llama "Proyecto" y sus temas "Tareas":
/// mismo modelo de datos, distinto vocabulario. Se guarda como TEXTO (misma
/// técnica que ModoSesion/TipoRecordatorio).
/// </summary>
public enum SubjectType
{
    Study,
    Work
}

/// <summary>
/// Materia de estudio (ej. "React", "Álgebra"). Nivel superior del CHUNKING:
/// Materia → Tema → Nota/Chunk (PRD §2.1, pilar 4).
///
/// Fase 8: si <see cref="Type"/> es Trabajo, la misma jerarquía se lee como
/// Proyecto → Tarea → (bitácoras y pendientes de cada bloque).
/// </summary>
public class Subject : Entity
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Fase 8.1: decide el flujo del ciclo. Las materias previas quedan en Estudio.</summary>
    public SubjectType Type { get; set; }

    public string? Description { get; set; }

    // Color de acento para la UI (hex, ej. "#7c3aed"); lo elige el usuario.
    public string? Color { get; set; }

    /// <summary>
    /// URL del curso o fuente de la materia (puente al vault). Si existe, el artefacto exportado
    /// lleva <c>course_url</c> en su frontmatter; si es nulo, esa línea simplemente no se escribe.
    /// POR QUÉ opcional: no todas las materias vienen de un curso con URL, y un valor vacío en
    /// el .md sería ruido que el Second Brain tendría que interpretar.
    /// </summary>
    public string? CourseUrl { get; set; }

    public DateTime CreatedAt { get; set; }

    // CONCEPTO: Propiedad de navegación (EF Core la materializa, pero para el
    // dominio es solo la relación 1:N Materia→Temas). "ICollection" y no "List"
    // para no atar el dominio a una implementación concreta (DIP de SOLID).
    public ICollection<Topic> Topics { get; set; } = new List<Topic>();
}
