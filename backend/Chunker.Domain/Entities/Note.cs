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
    public string Title { get; set; } = string.Empty;

    // El cuerpo se captura durante la fase de notas del Pomodoro,
    // idealmente por dictado de voz y DE MEMORIA (recuerdo activo, pilar 2).
    public string Body { get; set; } = string.Empty;

    // Metáfora/analogía opcional: "pegar" la idea a estructuras neuronales
    // existentes (técnica 14 del curso).
    public string? Metaphor { get; set; }

    public int? Difficulty { get; set; }

    /// <summary>
    /// Recurso (A2a, spec note-resource): la fuente de ESTA nota (fragmento de transcripción, apuntes
    /// o enlaces), pegada tal cual. Opcional: las notas existentes quedan en <c>null</c>.
    ///
    /// POR QUÉ no sale en el repaso: el Recurso se lee para validar la tarjeta, no para recordarla.
    /// Tampoco viaja al .md de Obsidian ni al export del vault (<c>NoteMarkdownExporter</c>).
    /// </summary>
    public string? Resource { get; set; }

    /// <summary>
    /// Marca de nota de referencia (puente al vault, Fase 1). Por defecto <c>false</c>: la nota
    /// se exporta como <c>recalled-chunk</c> (dictada de memoria, con su Q&amp;A y metáfora).
    /// <c>true</c> la exporta como <c>reference</c> (material de consulta, sin Q&amp;A ni metáfora).
    ///
    /// POR QUÉ es un bool y no un enum: el contrato con el Second Brain solo distingue estas
    /// dos clases emitibles desde una nota; las otras dos (transcript, worklog) nacen de otras
    /// entidades. Un booleano es lo mínimo fiel al contrato y se puede volver enum si hace falta.
    /// </summary>
    public bool IsReference { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Origen (change note-pomodoro-origin): el pomodoro en que nació esta nota, si nació en uno.
    ///
    /// QUÉ: FK opcional a <see cref="PomodoroSession"/>, mismo patrón que
    /// <see cref="ActionItem.CreatedInSessionId"/> — nullable para permitir SetNull y porque la mayoría
    /// de las notas NO nacen en un pomodoro (a mano en la Biblioteca, importadas, carga de curso).
    /// POR QUÉ: es la ÚNICA cosa que se guarda de la sesión (una referencia, nunca minutos ni
    /// estadísticas de tiempo — LHTL ficha 14, ilusión de productividad). Se fija al crear la nota y
    /// no cambia después, aunque la nota se edite.
    /// </summary>
    public Guid? PomodoroSessionId { get; set; }
    public PomodoroSession? PomodoroSession { get; set; }

    // Hash SHA-256 del contenido. Al reimportar un .md desde Obsidian se
    // compara este hash para saber si la nota cambió y detectar conflictos
    // (PRD §5.9). Se recalcula en cada guardado.
    public string ContentHash { get; set; } = string.Empty;

    // Fase 2 — chunking completo:
    // Tags libres (N:N con skip navigation, sin entidad intermedia).
    public ICollection<Tag> Tags { get; set; } = new List<Tag>();

    // Enlaces salientes ("esta nota conecta con…") y entrantes ("…y estas
    // conectan conmigo"). Misma relación vista desde cada extremo.
    public ICollection<NoteLink> OutgoingLinks { get; set; } = new List<NoteLink>();
    public ICollection<NoteLink> IncomingLinks { get; set; } = new List<NoteLink>();

    // Fase 3 — tarjetas de repaso que nacen de este chunk (0..N).
    public ICollection<Card> Cards { get; set; } = new List<Card>();

    // Fase 4 — referencias de video asociadas (N:N, PRD §5.5).
    public ICollection<VideoReference> Videos { get; set; } = new List<VideoReference>();
}
