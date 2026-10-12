using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Tarjeta de repaso (flashcard, PRD §5.4). Una nota genera 0..N tarjetas;
/// la TARJETA (no la nota) es la unidad que el algoritmo agenda — así puedes
/// enriquecer una nota con más tarjetas sin tocar el historial de las
/// existentes. Su Id (GUID) genera el marcador ^xxxxxxxx del .md exportado,
/// ancla del round-trip (PRD §9): al reimportar, la tarjeta se reconoce por
/// ese marcador y CONSERVA su estado de repaso.
/// </summary>
public class Card : Entity
{
    public Guid NoteId { get; set; }
    public Note? Note { get; set; }

    public string Pregunta { get; set; } = string.Empty;
    public string Respuesta { get; set; } = string.Empty;

    /// <summary>
    /// Metáfora/analogía OPCIONAL (Fase 7.5). Ancla la idea a algo que ya
    /// conoces — la analogía es una de las herramientas del curso, y
    /// <c>Note.Metafora</c> ya hacía esto a nivel de nota; esto lo baja a la
    /// tarjeta. En el repaso se muestra SOLO tras revelar la respuesta y
    /// colapsada: verla antes sería una pista gratis que arruina el recuerdo
    /// activo. NO viaja al .md de Obsidian (el contrato del plugin es
    /// "Pregunta :: Respuesta ^marker" y no se toca).
    /// </summary>
    public string? Metafora { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // 1:1 — cada tarjeta tiene exactamente una agenda de repaso.
    public ReviewSchedule? Schedule { get; set; }

    public ICollection<ReviewLog> Logs { get; set; } = new List<ReviewLog>();

    /// <summary>
    /// Marcador de bloque de Obsidian (^xxxxxxxx): los primeros 8 hex del
    /// GUID. Corto para no ensuciar el .md, suficientemente único dentro
    /// de una nota (el match al reimportar es por-nota, no global).
    /// </summary>
    public string Marker => Id.ToString("N")[..8];
}
