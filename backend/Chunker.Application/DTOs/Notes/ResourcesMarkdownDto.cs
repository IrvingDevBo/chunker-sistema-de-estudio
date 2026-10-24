namespace Chunker.Application.DTOs.Notes;

/// <summary>
/// Recursos juntados para copiar (A2b, spec note-resource): el Markdown con un <c>## título</c> por nota y
/// cuántas notas con Recurso entraron. La cantidad deja que la UI confirme "se copiaron N recursos".
/// </summary>
public record ResourcesMarkdownDto(string Markdown, int Cantidad);
