using Chunker.Domain.Common;

namespace Chunker.Domain.Entities;

/// <summary>
/// Etiqueta libre por nota (PRD §5.1). El nombre es único y normalizado
/// (minúsculas, sin espacios extremos): "React" y "react" son LA MISMA
/// etiqueta — así los tags agrupan de verdad en vez de fragmentarse.
/// Al exportar viajan en el frontmatter YAML (tags: [react, hooks]).
/// </summary>
public class Tag : Entity
{
    public string Nombre { get; set; } = string.Empty;

    // CONCEPTO: navegación "skip" de una relación N:N. No existe entidad
    // NoteTag en el dominio: EF Core crea y gestiona la tabla intermedia
    // solo (ver ChunkerDbContext). El dominio piensa en "una nota tiene
    // tags", no en filas de una tabla puente.
    public ICollection<Note> Notes { get; set; } = new List<Note>();
}
