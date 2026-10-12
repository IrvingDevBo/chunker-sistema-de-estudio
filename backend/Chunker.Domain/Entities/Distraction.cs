using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Pensamiento intruso anotado durante la fase de foco (PRD §5.2, "bandeja de
/// distracciones"). Fundamento del curso: la working memory tiene ~4 huecos;
/// escribir el pensamiento lo saca de la cabeza y libera el hueco sin romper
/// el foco (técnica 11, descarga de memoria de trabajo).
/// </summary>
public class Distraction : Entity
{
    public Guid PomodoroSessionId { get; set; }
    public PomodoroSession? PomodoroSession { get; set; }

    public string Texto { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
