using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Bitácora de cada archivo .md reimportado desde Obsidian (PRD §5.9):
/// qué se actualizó y qué se agregó. Auditable: si un import "rompió" algo,
/// aquí queda cuándo y qué archivo fue.
/// </summary>
public class ImportLog : Entity
{
    public string ArchivoNombre { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public int NotasActualizadas { get; set; }
    public int TarjetasAgregadas { get; set; }
    public int TarjetasActualizadas { get; set; }
    public int Conflictos { get; set; }
}
