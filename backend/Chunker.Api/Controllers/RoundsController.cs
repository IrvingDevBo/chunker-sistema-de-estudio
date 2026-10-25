using Chunker.Application.DTOs.Rounds;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// Rondas de práctica de entrevista (PRD Fase 6). Una ronda es un simulacro:
/// se elige un alcance, se responde de memoria y se exporta para que Claude la
/// evalúe. NO califica SM-2 (eso vive en /repaso).
/// </summary>
[ApiController]
[Route("api/rondas")]
[Authorize]
public class RoundsController : ControllerBase
{
    private readonly IRoundService _rondas;

    public RoundsController(IRoundService rondas) => _rondas = rondas;

    /// <summary>Crea una ronda con el alcance elegido y devuelve sus tarjetas ya ordenadas.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(RoundDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoundDetailDto>> Crear(CreateRoundDto dto, CancellationToken ct)
    {
        var ronda = await _rondas.CrearAsync(dto, ct);
        return CreatedAtAction(nameof(Get), new { id = ronda.Id }, ronda);
    }

    /// <summary>Historial de rondas, más recientes primero.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<RoundSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<RoundSummaryDto>>> List(CancellationToken ct) =>
        Ok(await _rondas.ListAsync(ct));

    /// <summary>La última ronda ABIERTA (para ofrecer retomarla); 204 si no hay.</summary>
    [HttpGet("abierta")]
    [ProducesResponseType(typeof(RoundDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<RoundDetailDto>> GetOpen(CancellationToken ct)
    {
        var ronda = await _rondas.GetLatestOpenAsync(ct);
        return ronda is null ? NoContent() : Ok(ronda);
    }

    /// <summary>Detalle de una ronda (practicar, retomar o revisar).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RoundDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoundDetailDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await _rondas.GetAsync(id, ct));

    /// <summary>Guarda mi respuesta (y auto-marcado opcional) a una tarjeta de la ronda.</summary>
    [HttpPost("{id:guid}/respuestas")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SaveAnswer(Guid id, SaveAnswerDto dto, CancellationToken ct)
    {
        await _rondas.SaveAnswerAsync(id, dto, ct);
        return NoContent();
    }

    /// <summary>Cierra la ronda (queda lista para evaluar).</summary>
    [HttpPost("{id:guid}/cerrar")]
    [ProducesResponseType(typeof(RoundDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoundDetailDto>> Cerrar(Guid id, CancellationToken ct) =>
        Ok(await _rondas.CerrarAsync(id, ct));

    /// <summary>"Practicar de nuevo" (A2g): nueva ronda Selection barajada con las tarjetas vivas de esta.</summary>
    [HttpPost("{id:guid}/repetir")]
    [ProducesResponseType(typeof(RoundDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RoundDetailDto>> Repetir(Guid id, CancellationToken ct)
    {
        var ronda = await _rondas.RepetirAsync(id, ct);
        return CreatedAtAction(nameof(Get), new { id = ronda.Id }, ronda);
    }

    /// <summary>
    /// Markdown de la ronda para pegar a Claude (Fase 6.3). Con <c>?withPrompt=true</c>
    /// (Fase 11.4) el texto viene precedido por el prompt de evaluación.
    /// </summary>
    [HttpGet("{id:guid}/markdown")]
    [ProducesResponseType(typeof(RoundMarkdownDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RoundMarkdownDto>> GetMarkdown(
        Guid id, [FromQuery] bool withPrompt, CancellationToken ct) =>
        Ok(await _rondas.GetMarkdownAsync(id, withPrompt, ct));
}
