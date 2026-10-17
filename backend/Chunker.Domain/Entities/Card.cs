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

    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;

    /// <summary>
    /// Metáfora/analogía OPCIONAL (Fase 7.5). Ancla la idea a algo que ya
    /// conoces — la analogía es una de las herramientas del curso, y
    /// <c>Note.Metaphor</c> ya hacía esto a nivel de nota; esto lo baja a la
    /// tarjeta. En el repaso se muestra SOLO tras revelar la respuesta y
    /// colapsada: verla antes sería una pista gratis que arruina el recuerdo
    /// activo. NO viaja al .md de Obsidian (el contrato del plugin es
    /// "Pregunta :: Respuesta ^marker" y no se toca).
    /// </summary>
    public string? Metaphor { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Fecha en que la tarjeta fue APROBADA (change separar-practica-y-repaso-espaciado).
    /// Nulo = EN PRÁCTICA: la tarjeta se practica pero NO entra al repaso espaciado
    /// ni a sus conteos. Con fecha = APROBADA: ya es material de retención.
    ///
    /// POR QUÉ el estado vive en la tarjeta y no en el tema: un tema acumula notas
    /// nuevas con cada pomodoro; si el estado viviera en el tema, las tarjetas nuevas
    /// de un tema ya aprobado entrarían directo a la retención sin pasar por la
    /// práctica — justo el defecto que este change corrige. Lo nuevo siempre nace en
    /// práctica (ApprovedAt nulo por defecto).
    ///
    /// POR QUÉ una FECHA y no un booleano: la fecha ancla la resiembra del primer
    /// repaso (las tarjetas sin historial se agendan desde que el tema graduó, no
    /// desde que se crearon) y deja rastro de cuándo graduó cada tarjeta.
    /// </summary>
    public DateTime? ApprovedAt { get; set; }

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
