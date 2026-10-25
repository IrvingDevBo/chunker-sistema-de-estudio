using Chunker.Application.DTOs.Import;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// Importador "Actualizar preguntas" (spec card-update-import, design D4): crea y actualiza tarjetas
/// desde el texto que sale de la revisión con la IA. La vista previa no escribe; el guardado es
/// todo-o-nada. Separado de <c>ImportController</c> porque su semántica es otra (reconciliar por
/// marcador global, no round-trip de .md).
/// </summary>
[ApiController]
[Route("api/card-updates")]
[Authorize]
public class CardUpdatesController : ControllerBase
{
    private readonly ICardUpdateImportService _import;

    public CardUpdatesController(ICardUpdateImportService import) => _import = import;

    /// <summary>Vista previa: cuántas se actualizan, se crean, quedan sin cambios y los errores. NO escribe.</summary>
    [HttpPost("preview")]
    [ProducesResponseType(typeof(CardUpdatePreviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CardUpdatePreviewDto>> Preview(CardUpdateRequestDto request, CancellationToken ct) =>
        Ok(await _import.PreviewAsync(request, ct));

    /// <summary>
    /// Aplica el lote. Con cualquier error responde 400 sin escribir nada (el cuerpo trae la vista previa
    /// con los errores); si no, aplica todo en un solo guardado y responde 200.
    /// </summary>
    [HttpPost("apply")]
    [ProducesResponseType(typeof(CardUpdatePreviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CardUpdatePreviewDto), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CardUpdatePreviewDto>> Apply(CardUpdateRequestDto request, CancellationToken ct)
    {
        var resultado = await _import.ApplyAsync(request, ct);
        return resultado.Errors.Count > 0 ? BadRequest(resultado) : Ok(resultado);
    }
}
