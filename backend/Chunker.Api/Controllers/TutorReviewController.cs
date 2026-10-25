using Chunker.Application.DTOs.Notes;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// "Revisar con IA" (spec ai-tutor-review): devuelve el texto que el frontend copia al portapapeles.
/// El de una nota cuelga de la nota; el de una selección es top-level porque cruza notas.
/// </summary>
[ApiController]
[Route("api")]
[Authorize]
public class TutorReviewController : ControllerBase
{
    private readonly ITutorReviewService _tutor;

    public TutorReviewController(ITutorReviewService tutor) => _tutor = tutor;

    /// <summary>Prompt de revisión de una nota: su Recurso, sus tarjetas y el protocolo de tutor de nota.</summary>
    [HttpGet("notes/{id:guid}/tutor-review")]
    [ProducesResponseType(typeof(TutorReviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TutorReviewDto>> ForNote(Guid id, CancellationToken ct) =>
        Ok(await _tutor.ForNoteAsync(id, ct));

    /// <summary>Prompt de revisión de una selección de tarjetas (práctica, repaso o panel de reportadas).</summary>
    [HttpPost("tutor-review")]
    [ProducesResponseType(typeof(TutorReviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TutorReviewDto>> ForSelection(TutorReviewRequestDto request, CancellationToken ct) =>
        Ok(await _tutor.ForSelectionAsync(request.CardIds, ct));

    /// <summary>Prompt de conexión entre temas elegidos, o de búsqueda profunda de la materia si no hay temas (A2f).</summary>
    [HttpPost("subjects/{id:guid}/connection-prompt")]
    [ProducesResponseType(typeof(TutorReviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TutorReviewDto>> ConnectionPrompt(Guid id, ConnectionPromptRequestDto request, CancellationToken ct) =>
        Ok(await _tutor.ConnectionPromptAsync(id, request.TopicIds, ct));
}
