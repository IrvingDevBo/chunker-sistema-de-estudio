using Chunker.Application.DTOs.ActionItems;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// Pendientes de una tarea/tema (PRD Fase 8.3). Listar/crear cuelgan del tema
/// (jerarquía); resolver es una ACCIÓN de negocio con su propia ruta, mismo
/// estilo que `POST /pomodoros/{id}/complete`.
/// </summary>
[ApiController]
[Route("api")]
[Authorize]
public class ActionItemsController : ControllerBase
{
    private readonly IActionItemService _pendientes;

    public ActionItemsController(IActionItemService pendientes) => _pendientes = pendientes;

    /// <summary>Pendientes del tema. `?openOnly=true` devuelve solo los no resueltos.</summary>
    [HttpGet("topics/{topicId:guid}/pendientes")]
    [ProducesResponseType(typeof(List<ActionItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ActionItemDto>>> GetByTopic(
        Guid topicId, [FromQuery] bool openOnly, CancellationToken ct) =>
        Ok(await _pendientes.GetByTopicAsync(topicId, openOnly, ct));

    [HttpPost("topics/{topicId:guid}/pendientes")]
    [ProducesResponseType(typeof(ActionItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ActionItemDto>> Create(
        Guid topicId, CreateActionItemDto dto, CancellationToken ct)
    {
        var creado = await _pendientes.CreateAsync(topicId, dto, ct);
        return CreatedAtAction(nameof(GetByTopic), new { topicId }, creado);
    }

    /// <summary>Marca el pendiente como resuelto (idempotente).</summary>
    [HttpPost("pendientes/{id:guid}/resolver")]
    [ProducesResponseType(typeof(ActionItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ActionItemDto>> Resolver(Guid id, CancellationToken ct) =>
        Ok(await _pendientes.ResolverAsync(id, ct));

    [HttpDelete("pendientes/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _pendientes.DeleteAsync(id, ct);
        return NoContent();
    }
}
