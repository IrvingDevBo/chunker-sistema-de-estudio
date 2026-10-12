using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Nota atómica = "chunk" de conocimiento (una idea por nota, estilo
/// Zettelkasten, PRD §2.3). Es la unidad que se exporta a Obsidian como .md.
/// Su Id (Guid) viaja en el frontmatter YAML del .md y es el ancla del
/// round-trip: al reimportar, la app reconoce la nota por este Id (PRD §5.9).
/// </summary>
public class Note : Entity
{
    public Guid TopicId { get; set; }
    public Topic? Topic { get; set; }

    // Título obligatorio y separado del cuerpo (PRD §5.3).
    public string Titulo { get; set; } = string.Empty;

    // El cuerpo se captura durante la fase de notas del Pomodoro,
    // idealmente por dictado de voz y DE MEMORIA (recuerdo activo, pilar 2).
    public string Cuerpo { get; set; } = string.Empty;

    // Metáfora/analogía opcional: "pegar" la idea a estructuras neuronales
    // existentes (técnica 14 del curso).
    public string? Metafora { get; set; }

    public int? Dificultad { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Hash SHA-256 del contenido. Al reimportar un .md desde Obsidian se
    // compara este hash para saber si la nota cambió y detectar conflictos
    // (PRD §5.9). Se recalcula en cada guardado.
    public string ContentHash { get; set; } = string.Empty;

    // Fase 2 — chunking completo:
    // Tags libres (N:N con skip navigation, sin entidad intermedia).
    public ICollection<Tag> Tags { get; set; } = new List<Tag>();

    // Enlaces salientes ("esta nota conecta con…") y entrantes ("…y estas
    // conectan conmigo"). Misma relación vista desde cada extremo.
    public ICollection<NoteLink> LinksSalientes { get; set; } = new List<NoteLink>();
    public ICollection<NoteLink> LinksEntrantes { get; set; } = new List<NoteLink>();

    // Fase 3 — tarjetas de repaso que nacen de este chunk (0..N).
    public ICollection<Card> Cards { get; set; } = new List<Card>();

    // Fase 4 — referencias de video asociadas (N:N, PRD §5.5).
    public ICollection<VideoReference> Videos { get; set; } = new List<VideoReference>();
}
