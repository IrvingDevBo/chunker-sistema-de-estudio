using Chunker.Application.DTOs.Import;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// Round-trip Obsidian → app (PRD §5.9). El cliente sube el CONTENIDO de los
/// .md (pegado o leído de archivos); no hay acceso directo al vault —
/// coherente con el flujo copiar/pegar del MVP.
/// </summary>
[ApiController]
[Route("api/import")]
[Authorize]
public class ImportController : ControllerBase
{
    private readonly IImportService _import;

    public ImportController(IImportService import) => _import = import;

    /// <summary>Reimporta uno o varios .md; devuelve el resumen de la reconciliación.</summary>
    [HttpPost("markdown")]
    [ProducesResponseType(typeof(ImportSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ImportSummaryDto>> ImportMarkdown(
        ImportRequestDto request, CancellationToken ct) =>
        Ok(await _import.ImportAsync(request, ct));
}
