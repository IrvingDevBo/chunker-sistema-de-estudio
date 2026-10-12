using Chunker.Application.DTOs.Notes;
using Chunker.Application.DTOs.Pomodoros;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// Bitácora por materia (Fase 12.3).
///
/// Va en su propio controlador y no en <c>PomodorosController</c> porque las
/// rutas cuelgan de la MATERIA, no de una sesión: se consulta "la bitácora de
/// esta materia", aunque el dato viva en `PomodoroSession.Bitacora`.
///
/// Sirve igual a los dos modos. En Trabajo es el cierre del bloque (Fase 8);
/// en Estudio, lo que hiciste cuando el material resultó procedimental (Fase 12.1).
/// El filtro por materia es lo que impide que se mezclen: son materias distintas.
/// </summary>
[ApiController]
[Route("api")]
[Authorize]
public class BitacoraController : ControllerBase
{
    private readonly IPomodoroService _pomodoros;

    public BitacoraController(IPomodoroService pomodoros) => _pomodoros = pomodoros;

    /// <summary>Entradas de bitácora de una materia, más recientes primero.</summary>
    [HttpGet("subjects/{subjectId:guid}/bitacora")]
    [ProducesResponseType(typeof(List<BitacoraEntradaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<BitacoraEntradaDto>>> Get(Guid subjectId, CancellationToken ct) =>
        Ok(await _pomodoros.GetBitacoraAsync(subjectId, ct));

    /// <summary>La bitácora de esa materia como UN documento markdown.</summary>
    [HttpGet("subjects/{subjectId:guid}/bitacora/markdown")]
    [ProducesResponseType(typeof(MarkdownExportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MarkdownExportDto>> GetMarkdown(Guid subjectId, CancellationToken ct) =>
        Ok(await _pomodoros.GetBitacoraMarkdownAsync(subjectId, ct));
}
