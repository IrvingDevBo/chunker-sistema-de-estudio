namespace Chunker.Application.DTOs.Import;

/// <summary>Un archivo .md a reimportar: nombre + contenido pegado/subido.</summary>
public record ImportFileDto(string Name, string Content);

/// <summary>Petición de reimportación (uno o varios .md, PRD §5.9).</summary>
public record ImportRequestDto(List<ImportFileDto> Files);

/// <summary>Resultado por archivo: qué pasó con él.</summary>
public record ImportFileResultDto(
    string Name,
    string Status,           // "actualizada" | "sin-cambios" | "sin-id" | "id-invalido" | "no-encontrada" | "error"
    string? Detail,
    int CardsAdded,
    int CardsUpdated);

/// <summary>Resumen total de la importación (se persiste en ImportLog).</summary>
public record ImportSummaryDto(
    int NotesUpdated,
    int CardsAdded,
    int CardsUpdated,
    int Conflicts,
    List<ImportFileResultDto> Files);
