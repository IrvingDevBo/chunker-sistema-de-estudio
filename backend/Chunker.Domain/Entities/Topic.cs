using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Tema dentro de una materia (ej. React → "Hooks"). Nivel intermedio del
/// chunking (PRD §7).
/// </summary>
public class Topic : Entity
{
    // Clave foránea explícita + navegación: EF Core las asocia por convención.
    public Guid SubjectId { get; set; }
    public Subject? Subject { get; set; }

    public string Name { get; set; } = string.Empty;

    // Dificultad percibida 1–5 (opcional). En v2 alimenta "hard start"
    // (empezar por lo difícil) y práctica deliberada (PRD §2.2, técnicas 12-13).
    public int? Difficulty { get; set; }

    /// <summary>
    /// Fase 8.4: cuánto CREES que tomará (minutos, opcional). En Estudio,
    /// dominar el tema; en Trabajo, terminar la tarea. El tiempo REAL nunca se
    /// captura a mano: se deriva sumando el foco de las sesiones completadas.
    /// La estimación del curso/proyecto entero NO se almacena — es la suma de
    /// sus temas (lo derivable no se guarda, mismo criterio que Card.Marker).
    /// </summary>
    public int? EstimatedTimeMin { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Marca el tema "Conexiones y escenarios" de la materia (A2f, spec connection-questions). Chunker lo
    /// crea la primera vez que hace falta y lo reconoce por ESTA marca, no por su nombre: si el usuario lo
    /// renombra, sigue siendo ese tema. Default <c>false</c>; a lo sumo uno por materia.
    /// </summary>
    public bool IsConnections { get; set; }

    public ICollection<Note> Notes { get; set; } = new List<Note>();

    /// <summary>Fase 8.3: pendientes anclados a este tema/tarea (cascada: son sub-ítems suyos).</summary>
    public ICollection<ActionItem> ActionItems { get; set; } = new List<ActionItem>();
}
