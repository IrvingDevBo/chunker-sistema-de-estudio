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

    /// <summary>
    /// Estado por tarjeta para elegirlas en una práctica (spec practice-card-selection, 7.2):
    /// pregunta y estados (aprobada, fallas desde la edición, marcada, reportada), SIN la respuesta.
    /// </summary>
    [HttpGet("notes/{noteId:guid}/cards/practice-state")]
    [ProducesResponseType(typeof(List<PracticeCardStateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<PracticeCardStateDto>>> GetPracticeState(Guid noteId, CancellationToken ct) =>
        Ok(await _cards.GetPracticeStateByNoteAsync(noteId, ct));

    /// <summary>
    /// D5: lo mismo que por nota, para TODAS las notas del tema (vista por tema del mapa de tarjetas). 404 si el
    /// tema no existe. Nunca incluye la respuesta de la tarjeta.
    /// </summary>
    [HttpGet("topics/{topicId:guid}/cards/practice-state")]
    [ProducesResponseType(typeof(List<PracticeCardStateDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<PracticeCardStateDto>>> GetPracticeStateByTopic(Guid topicId, CancellationToken ct) =>
        Ok(await _cards.GetPracticeStateByTopicAsync(topicId, ct));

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

    /// <summary>
    /// Cola diaria de repaso, mezclada entre materias. `subjects` es una lista de ids
    /// separados por coma: si se pasa, la cola se acota a esas materias (sigue barajada
    /// entre ellas). Si se omite, devuelve todas las vencidas como antes.
    /// </summary>
    [HttpGet("reviews/due")]
    [ProducesResponseType(typeof(List<DueCardDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DueCardDto>>> GetDue(
        [FromQuery] string? subjects, [FromQuery] string? topics, [FromQuery] bool continueReturn, [FromQuery] int? limit, CancellationToken ct)
    {
        var ids = ParseSubjectIds(subjects);
        // `topics=A,B` (ids de tema): acota además por tema; con `subjects` es la intersección.
        // Mismo parseo tolerante y mismo fail-closed que `subjects`. Sin él, nada cambia.
        var topicIds = ParseSubjectIds(topics);
        if (!string.IsNullOrWhiteSpace(topics) && topicIds!.Count == 0)
            return Ok(new List<DueCardDto>());
        // CONCEPTO: filtro fail-closed. Si `subjects` se envió pero ningún id es válido,
        // la respuesta es VACÍA; no se llama al servicio con "sin filtro". Por qué: un filtro
        // que se rompe no debe ensancharse en silencio y mostrar tarjetas de materias no pedidas.
        if (!string.IsNullOrWhiteSpace(subjects) && ids!.Count == 0)
            return Ok(new List<DueCardDto>());

        var cola = await _cards.GetDueAsync(ids, topicIds, continueReturn, ct);
        // D6 (flujos-diarios-completos): `limit` recorta la cola DESPUÉS de barajar (el servicio ya la entrega
        // mezclada). Un valor <= 0 se ignora: no es un tope válido, no debe vaciar la cola.
        return Ok(limit is > 0 ? cola.Take(limit.Value).ToList() : cola);
    }

    /// <summary>
    /// Próximo vencimiento (pantalla final del repaso): fecha de la tarjeta aprobada más próxima y cuántas vencen
    /// ese día local. 204 si no hay tarjetas aprobadas con agenda futura.
    /// </summary>
    [HttpGet("reviews/next")]
    [ProducesResponseType(typeof(NextReviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<NextReviewDto>> GetNextReview(CancellationToken ct)
    {
        var siguiente = await _cards.GetNextReviewAsync(ct);
        return siguiente is null ? NoContent() : Ok(siguiente);
    }

    /// <summary>Cuántas tocan hoy (badge del tablero). Acepta el mismo filtro `subjects` que la cola.</summary>
    [HttpGet("reviews/due-count")]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    public async Task<ActionResult<int>> GetDueCount(
        [FromQuery] string? subjects, CancellationToken ct)
    {
        var ids = ParseSubjectIds(subjects);
        // Mismo criterio fail-closed que la cola: `subjects` enviado sin ids válidos => 0.
        if (!string.IsNullOrWhiteSpace(subjects) && ids!.Count == 0)
            return Ok(0);

        return Ok(await _cards.CountDueAsync(ids, ct));
    }

    /// <summary>
    /// Convierte `subjects=A,B` en ids. Sin query devuelve null (camino de siempre).
    /// CONCEPTO: parseo tolerante, igual que `study/interleaved?topics=`: los ids que no
    /// son Guid se IGNORAN (no 400). Por qué: un id mal formado no debe romper el tablero.
    /// Ojo: una lista vacía devuelta aquí significa "sin filtro" para el SERVICIO (D4), por
    /// eso los endpoints la chequean antes: si `subjects` vino con texto y no quedó ningún
    /// id, responden vacío en vez de pasarle la lista vacía al servicio.
    /// </summary>
    private static IReadOnlyCollection<Guid>? ParseSubjectIds(string? subjects)
    {
        if (subjects is null) return null;

        return subjects
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Guid.TryParse(s, out var g) ? g : (Guid?)null)
            .Where(g => g.HasValue)
            .Select(g => g!.Value)
            .ToList();
    }

    /// <summary>
    /// Marca "revisar" (A2e, spec ai-tutor-review): pone o quita la marca sin tocar la fecha de edición.
    /// Editar la tarjeta la cierra por derivación (no hay botón de "resolver").
    /// </summary>
    [HttpPut("cards/{id:guid}/review-request")]
    [ProducesResponseType(typeof(CardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CardDto>> SetReviewRequest(Guid id, ReviewRequestFlagDto dto, CancellationToken ct) =>
        Ok(await _cards.SetReviewRequestAsync(id, dto.Requested, ct));

    /// <summary>Autoevaluación (otraVez/dificil/bien/facil): recalcula con SM-2.</summary>
    [HttpPost("cards/{id:guid}/review")]
    [ProducesResponseType(typeof(CardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CardDto>> Review(Guid id, ReviewRequestDto dto, CancellationToken ct) =>
        Ok(await _cards.ReviewAsync(id, dto, ct));

    /// <summary>Deshace la última calificación de la tarjeta (ventana de 60 s): restaura la agenda previa y borra el log.</summary>
    [HttpPost("cards/{id:guid}/review/undo")]
    [ProducesResponseType(typeof(CardDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CardDto>> UndoReview(Guid id, UndoReviewDto dto, CancellationToken ct) =>
        Ok(await _cards.UndoReviewAsync(id, dto, ct));
}
