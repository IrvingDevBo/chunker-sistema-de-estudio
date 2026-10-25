namespace Chunker.Application.DTOs.Import;

/// <summary>
/// Desde dónde se importa (spec card-update-import, design D4). Decide qué pasa con una tarjeta
/// SIN metadatos: desde una <c>note</c> se crea en esa nota; desde el resto es un error (no hay
/// nota de destino). <c>connection</c> (grupo 8) crea una nota nueva en el tema de conexiones.
/// </summary>
/// <param name="Kind">"note" | "selection" | "connection".</param>
/// <param name="NoteId">Nota de destino cuando <paramref name="Kind"/> es "note".</param>
/// <param name="SubjectId">Materia cuando <paramref name="Kind"/> es "connection".</param>
/// <param name="Deep">Búsqueda profunda (connection): exige fuentes.</param>
public record CardUpdateContextDto(string Kind, Guid? NoteId = null, Guid? SubjectId = null, bool Deep = false);

/// <summary>Pedido del importador: el texto pegado y su contexto.</summary>
public record CardUpdateRequestDto(string Text, CardUpdateContextDto Context);

/// <summary>Vista previa: cuántas se actualizan, se crean, quedan sin cambios y la lista de errores.</summary>
public record CardUpdatePreviewDto(int Updates, int Creates, int Unchanged, List<string> Errors);
