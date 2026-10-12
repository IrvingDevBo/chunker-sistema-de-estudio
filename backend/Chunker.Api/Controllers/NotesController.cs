using Chunker.Application.DTOs.Notes;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// CRUD de notas/chunks. Mismo criterio de rutas que TopicsController:
/// el listado cuelga del tema (jerarquía), el resto es plano por id.
/// </summary>
[ApiController]
[Route("api")]
[Authorize]
public class NotesController : ControllerBase
{
    private readonly INoteService _notes;

    public NotesController(INoteService notes) => _notes = notes;

    [HttpGet("topics/{topicId:guid}/notes")]
    [ProducesResponseType(typeof(List<NoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<NoteDto>>> GetByTopic(Guid topicId, CancellationToken ct) =>
        Ok(await _notes.GetByTopicAsync(topicId, ct));

    [HttpGet("notes/{id:guid}")]
    [ProducesResponseType(typeof(NoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NoteDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await _notes.GetByIdAsync(id, ct));

    [HttpPost("notes")]
    [ProducesResponseType(typeof(NoteDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NoteDto>> Create(CreateNoteDto dto, CancellationToken ct)
    {
        var creada = await _notes.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetById), new { id = creada.Id }, creada);
    }

    [HttpPut("notes/{id:guid}")]
    [ProducesResponseType(typeof(NoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NoteDto>> Update(
        Guid id, UpdateNoteDto dto, CancellationToken ct) =>
        Ok(await _notes.UpdateAsync(id, dto, ct));

    [HttpDelete("notes/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _notes.DeleteAsync(id, ct);
        return NoContent();
    }

    // ------------------- Fase 2: tags, enlaces y exportación -------------------

    /// <summary>Reemplaza el conjunto de tags de la nota (PUT = estado final, idempotente).</summary>
    [HttpPut("notes/{id:guid}/tags")]
    [ProducesResponseType(typeof(NoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NoteDto>> SetTags(Guid id, SetTagsDto dto, CancellationToken ct) =>
        Ok(await _notes.SetTagsAsync(id, dto, ct));

    /// <summary>Crea un enlace hacia otra nota (wikilink al exportar).</summary>
    [HttpPost("notes/{id:guid}/links")]
    [ProducesResponseType(typeof(NoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<NoteDto>> AddLink(Guid id, CreateLinkDto dto, CancellationToken ct) =>
        Ok(await _notes.AddLinkAsync(id, dto, ct));

    [HttpDelete("notes/{id:guid}/links/{toNoteId:guid}")]
    [ProducesResponseType(typeof(NoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NoteDto>> RemoveLink(Guid id, Guid toNoteId, CancellationToken ct) =>
        Ok(await _notes.RemoveLinkAsync(id, toNoteId, ct));

    /// <summary>Markdown de Obsidian de una nota (frontmatter YAML + wikilinks).</summary>
    [HttpGet("notes/{id:guid}/markdown")]
    [ProducesResponseType(typeof(MarkdownExportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MarkdownExportDto>> GetMarkdown(Guid id, CancellationToken ct) =>
        Ok(await _notes.GetMarkdownAsync(id, ct));

    /// <summary>Markdown de TODAS las notas de un tema (un .md por nota, decisión §12.4).</summary>
    [HttpGet("topics/{topicId:guid}/markdown")]
    [ProducesResponseType(typeof(List<MarkdownExportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<MarkdownExportDto>>> GetTopicMarkdown(Guid topicId, CancellationToken ct) =>
        Ok(await _notes.GetMarkdownByTopicAsync(topicId, ct));

    /// <summary>
    /// Fase 12.2: markdown de TODAS las notas de una materia (todos sus temas).
    /// Devuelve la misma lista "un .md por nota" que la exportación por tema —
    /// el separador entre archivos lo pone el cliente (D-16).
    /// </summary>
    [HttpGet("subjects/{subjectId:guid}/notes/markdown")]
    [ProducesResponseType(typeof(List<MarkdownExportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<MarkdownExportDto>>> GetSubjectMarkdown(Guid subjectId, CancellationToken ct) =>
        Ok(await _notes.GetMarkdownBySubjectAsync(subjectId, ct));
}
