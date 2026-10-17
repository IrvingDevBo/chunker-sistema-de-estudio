using Chunker.Application.DTOs.Topics;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// CONCEPTO: Rutas anidadas (nested resources) en REST.
/// Listar/crear temas cuelga de su materia (api/subjects/{id}/topics) porque
/// un tema no existe sin materia: la URL expresa la jerarquía del chunking.
/// Editar/borrar usan la ruta plana (api/topics/{id}) porque el tema ya
/// tiene identidad propia. Por eso este controller define [Route("api")] a
/// nivel de clase y cada acción declara su ruta completa.
/// </summary>
[ApiController]
[Route("api")]
[Authorize]
public class TopicsController : ControllerBase
{
    private readonly ITopicService _topics;

    public TopicsController(ITopicService topics) => _topics = topics;

    [HttpGet("subjects/{subjectId:guid}/topics")]
    [ProducesResponseType(typeof(List<TopicDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<TopicDto>>> GetBySubject(Guid subjectId, CancellationToken ct) =>
        Ok(await _topics.GetBySubjectAsync(subjectId, ct));

    [HttpPost("subjects/{subjectId:guid}/topics")]
    [ProducesResponseType(typeof(TopicDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TopicDto>> Create(
        Guid subjectId, CreateTopicDto dto, CancellationToken ct)
    {
        var creado = await _topics.CreateAsync(subjectId, dto, ct);
        return CreatedAtAction(nameof(GetBySubject), new { subjectId }, creado);
    }

    [HttpPut("topics/{id:guid}")]
    [ProducesResponseType(typeof(TopicDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TopicDto>> Update(
        Guid id, UpdateTopicDto dto, CancellationToken ct) =>
        Ok(await _topics.UpdateAsync(id, dto, ct));

    [HttpDelete("topics/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _topics.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>
    /// Aprobar un tema (change separar-practica-y-repaso-espaciado): sus tarjetas en
    /// práctica pasan a aprobadas y entran al repaso espaciado. Acción de negocio
    /// sobre el tema ya identificado, por eso cuelga de la ruta plana con un verbo.
    /// </summary>
    [HttpPost("topics/{id:guid}/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        await _topics.ApproveAsync(id, ct);
        return NoContent();
    }

    /// <summary>Devolver un tema a la práctica: sus tarjetas vuelven a práctica sin perder agenda ni historial.</summary>
    [HttpPost("topics/{id:guid}/return-to-practice")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReturnToPractice(Guid id, CancellationToken ct)
    {
        await _topics.ReturnToPracticeAsync(id, ct);
        return NoContent();
    }
}
