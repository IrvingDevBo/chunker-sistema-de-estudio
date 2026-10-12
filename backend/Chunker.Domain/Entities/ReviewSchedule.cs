using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Estado del repaso espaciado de UNA tarjeta (PRD §7): el "cuándo toca" y
/// los parámetros que SM-2 va ajustando. Se ancla a la tarjeta (no a la
/// nota) para no perder el progreso al editar la nota (decisión del PRD).
/// </summary>
public class ReviewSchedule : Entity
{
    public Guid CardId { get; set; }
    public Card? Card { get; set; }

    /// <summary>Días hasta el próximo repaso (0 = vuelve hoy mismo).</summary>
    public int Intervalo { get; set; }

    /// <summary>
    /// Factor de facilidad de SM-2 (por defecto 2.5, mínimo 1.3): cuánto se
    /// estira el intervalo en cada acierto. Baja cuando fallas, sube con "fácil".
    /// </summary>
    public double EaseFactor { get; set; } = 2.5;

    /// <summary>Aciertos consecutivos (se reinicia con "otra vez").</summary>
    public int Repeticiones { get; set; }

    /// <summary>Cuándo vuelve a la cola (las nuevas nacen "para hoy").</summary>
    public DateTime ProximoRepaso { get; set; }

    /// <summary>"otraVez" | "dificil" | "bien" | "facil" (null = nunca repasada).</summary>
    public string? UltimoResultado { get; set; }
}
