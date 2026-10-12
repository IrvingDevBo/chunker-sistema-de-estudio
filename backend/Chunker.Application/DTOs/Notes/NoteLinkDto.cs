namespace Chunker.Application.DTOs.Notes;

/// <summary>Enlace saliente de una nota: a qué nota apunta y su título (para mostrar y para el wikilink).</summary>
public record NoteLinkDto(Guid ToNoteId, string Titulo);

/// <summary>Entrada para crear un enlace.</summary>
public record CreateLinkDto(Guid ToNoteId);

/// <summary>Entrada para reemplazar el conjunto de tags de una nota.</summary>
public record SetTagsDto(List<string> Tags);

/// <summary>Markdown exportado listo para Obsidian: nombre de archivo sugerido + contenido.</summary>
public record MarkdownExportDto(string FileName, string Markdown);
