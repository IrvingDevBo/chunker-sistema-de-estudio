using Chunker.Application.DTOs.Videos;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>Referencias de video (PRD §5.5): CRUD + asociación con notas.</summary>
[ApiController]
[Route("api")]
[Authorize]
public class VideosController : ControllerBase
{
    private readonly IVideoService _videos;

    public VideosController(IVideoService videos) => _videos = videos;

    [HttpGet("videos")]
    [ProducesResponseType(typeof(List<VideoDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<VideoDto>>> GetAll(CancellationToken ct) =>
        Ok(await _videos.GetAllAsync(ct));

    [HttpPost("videos")]
    [ProducesResponseType(typeof(VideoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<VideoDto>> Create(CreateVideoDto dto, CancellationToken ct)
    {
        var creado = await _videos.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetAll), null, creado);
    }

    [HttpPut("videos/{id:guid}")]
    [ProducesResponseType(typeof(VideoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VideoDto>> Update(Guid id, UpdateVideoDto dto, CancellationToken ct) =>
        Ok(await _videos.UpdateAsync(id, dto, ct));

    [HttpDelete("videos/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _videos.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>Asocia un video existente a una nota (N:N).</summary>
    [HttpPost("notes/{noteId:guid}/videos/{videoId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Link(Guid noteId, Guid videoId, CancellationToken ct)
    {
        await _videos.LinkToNoteAsync(noteId, videoId, ct);
        return NoContent();
    }

    [HttpDelete("notes/{noteId:guid}/videos/{videoId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unlink(Guid noteId, Guid videoId, CancellationToken ct)
    {
        await _videos.UnlinkFromNoteAsync(noteId, videoId, ct);
        return NoContent();
    }
}
