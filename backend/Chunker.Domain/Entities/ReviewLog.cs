using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Historial: cada autoevaluación queda registrada (PRD §7). Es la materia
/// prima de la estadística de retención ("qué se me resiste" → señal de
/// práctica deliberada, técnica 13) y de la migración futura a FSRS (v2),
/// que se entrena con el historial completo.
/// </summary>
public class ReviewLog : Entity
{
    public Guid CardId { get; set; }
    public Card? Card { get; set; }

    public DateTime Fecha { get; set; }

    /// <summary>"otraVez" | "dificil" | "bien" | "facil".</summary>
    public string Calificacion { get; set; } = string.Empty;
}
