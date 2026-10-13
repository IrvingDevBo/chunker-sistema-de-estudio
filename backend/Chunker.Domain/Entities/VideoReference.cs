using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Referencia de video (PRD §5.5): URL + transcripción PEGADA A MANO
/// (no-objetivo v1: no se descargan transcripciones ni se hace scraping).
/// Se asocia N:N con notas y viaja en el .md exportado como enlace.
/// </summary>
public class VideoReference : Entity
{
    public string Url { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Platform { get; set; }

    // Texto plano; la búsqueda dentro de transcripciones es v2 (PRD §5.5).
    public string? Transcript { get; set; }

    public DateTime CreatedAt { get; set; }

    // N:N con skip navigation (misma técnica que Note↔Tag).
    public ICollection<Note> Notes { get; set; } = new List<Note>();
}
