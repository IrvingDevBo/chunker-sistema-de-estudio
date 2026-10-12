namespace Chunker.Application.DTOs.Import;

/// <summary>Un archivo .md a reimportar: nombre + contenido pegado/subido.</summary>
public record ImportFileDto(string Nombre, string Contenido);

/// <summary>Petición de reimportación (uno o varios .md, PRD §5.9).</summary>
public record ImportRequestDto(List<ImportFileDto> Archivos);

/// <summary>Resultado por archivo: qué pasó con él.</summary>
public record ImportFileResultDto(
    string Nombre,
    string Estado,           // "actualizada" | "sin-cambios" | "sin-id" | "no-encontrada" | "error"
    string? Detalle,
    int TarjetasAgregadas,
    int TarjetasActualizadas);

/// <summary>Resumen total de la importación (se persiste en ImportLog).</summary>
public record ImportSummaryDto(
    int NotasActualizadas,
    int TarjetasAgregadas,
    int TarjetasActualizadas,
    int Conflictos,
    List<ImportFileResultDto> Archivos);
