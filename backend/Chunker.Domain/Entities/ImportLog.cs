using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Bitácora de cada archivo .md reimportado desde Obsidian (PRD §5.9):
/// qué se actualizó y qué se agregó. Auditable: si un import "rompió" algo,
/// aquí queda cuándo y qué archivo fue.
/// </summary>
public class ImportLog : Entity
{
    public string FileName { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public int NotesUpdated { get; set; }
    public int CardsAdded { get; set; }
    public int CardsUpdated { get; set; }
    public int Conflicts { get; set; }
}
