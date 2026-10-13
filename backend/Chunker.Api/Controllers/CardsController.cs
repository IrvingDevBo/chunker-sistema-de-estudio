using Chunker.Application.DTOs.Cards;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// Tarjetas y repaso espaciado. Rutas: las tarjetas cuelgan de su nota
/// (jerarquía), el repaso es una ACCIÓN de negocio (POST /review) y la cola
/// del día es un recurso propio (/api/reviews/due).
/// </summary>
[ApiController]
[Route("api")]
[Authorize]
public class CardsController : ControllerBase
{
    private readonly ICardService _cards;

    public CardsController(ICardService cards) => _cards = cards;

    [HttpGet("notes/{noteId:guid}/cards")]
    [ProducesResponseType(typeof(List<CardDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<CardDto>>> GetByNote(Guid noteId, CancellationToken ct) =>
        Ok(await _cards.GetByNoteAsync(noteId, ct));

    [HttpPost("notes/{noteId:guid}/cards")]
    [ProducesResponseType(typeof(CardDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CardDto>> Create(Guid noteId, CreateCardDto dto, CancellationToken ct)
    {
        var creada = await _cards.CreateAsync(noteId, dto, ct);
        return CreatedAtAction(nameof(GetByNote), new { noteId }, creada);
    }

    /// <summary>
    /// Carga masiva (Fase 6.1): crea una nota contenedora en el tema y cuelga de
    /// ella todas las tarjetas del lote pegado ("banco de preguntas").
    /// </summary>
    [HttpPost("topics/{topicId:guid}/cards/lote")]
    [ProducesResponseType(typeof(CardBatchResultDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CardBatchResultDto>> CreateLote(Guid topicId, CreateCardBatchDto dto, CancellationToken ct)
    {
        var resultado = await _cards.CreateLoteAsync(topicId, dto, ct);
        return CreatedAtAction(nameof(GetByNote), new { noteId = resultado.NoteId }, resultado);
    }

    [HttpPut("cards/{id:guid}")]
    [ProducesResponseType(typeof(CardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CardDto>> Update(Guid id, UpdateCardDto dto, CancellationToken ct) =>
        Ok(await _cards.UpdateAsync(id, dto, ct));

    [HttpDelete("cards/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _cards.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>Cola diaria de repaso, mezclada entre materias.</summary>
    [HttpGet("reviews/due")]
    [ProducesResponseType(typeof(List<DueCardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DueCardDto>>> GetDue(CancellationToken ct) =>
        Ok(await _cards.GetDueAsync(ct));

    /// <summary>Cuántas tocan hoy (badge del tablero).</summary>
    [HttpGet("reviews/due-count")]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    public async Task<ActionResult<int>> GetDueCount(CancellationToken ct) =>
        Ok(await _cards.CountDueAsync(ct));

    /// <summary>Autoevaluación (otraVez/dificil/bien/facil): recalcula con SM-2.</summary>
    [HttpPost("cards/{id:guid}/review")]
    [ProducesResponseType(typeof(CardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CardDto>> Review(Guid id, ReviewRequestDto dto, CancellationToken ct) =>
        Ok(await _cards.ReviewAsync(id, dto, ct));
}
