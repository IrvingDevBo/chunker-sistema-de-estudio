using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Enlace dirigido entre dos notas (PRD §5.1): materializa CÓMO ENCAJAN los
/// chunks (pilar 4 del curso — las piezas del rompecabezas). Al exportar se
/// convierte en un wikilink [[Título de la nota destino]] de Obsidian.
/// Es una relación de Note consigo misma (self-referencing), por eso lleva
/// DOS claves foráneas a la misma tabla con roles distintos (From/To).
/// </summary>
public class NoteLink : Entity
{
    public Guid FromNoteId { get; set; }
    public Note? From { get; set; }

    public Guid ToNoteId { get; set; }
    public Note? To { get; set; }
}
