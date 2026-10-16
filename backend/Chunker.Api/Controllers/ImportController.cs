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
    private readonly ICourseImportService _courseImport;

    public ImportController(IImportService import, ICourseImportService courseImport)
    {
        _import = import;
        _courseImport = courseImport;
    }

    /// <summary>Reimporta uno o varios .md; devuelve el resumen de la reconciliación.</summary>
    [HttpPost("markdown")]
    [ProducesResponseType(typeof(ImportSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ImportSummaryDto>> ImportMarkdown(
        ImportRequestDto request, CancellationToken ct) =>
        Ok(await _import.ImportAsync(request, ct));

    /// <summary>
    /// Carga EN BLOQUE un curso estudiado offline: crea la jerarquía
    /// materia→tema→nota→tarjeta de un .md jerárquico y devuelve el resumen.
    ///
    /// POR QUÉ una vía SEPARADA de <c>/import/markdown</c> (design D4): el round-trip
    /// RECONCILIA notas existentes por su GUID; esta vía CREA jerarquía nueva. Son dos
    /// semánticas distintas (reconciliar vs. crear) y mezclarlas confundiría a la UI.
    ///
    /// Responde 200 incluso cuando el archivo se rechaza: el rechazo es un RESULTADO
    /// DE NEGOCIO reportado en <c>rejectionReason</c> del resumen, no un error HTTP.
    /// </summary>
    [HttpPost("course")]
    [ProducesResponseType(typeof(CourseImportSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CourseImportSummaryDto>> ImportCourse(
        CourseImportRequestDto request, CancellationToken ct) =>
        Ok(await _courseImport.ImportCourseAsync(request.Content, request.SubjectId, ct));
}
