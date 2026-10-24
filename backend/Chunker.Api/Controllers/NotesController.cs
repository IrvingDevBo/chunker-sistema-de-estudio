using Chunker.Application.DTOs.Notes;
using Chunker.Application.Services;
using Chunker.Infrastructure.Vault;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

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
    private readonly IVaultExportService _vaultExport;
    private readonly VaultSettings _vaultSettings;

    /// <summary>
    /// CONCEPTO: la API es la capa que conoce la CONFIGURACIÓN (VaultSettings, en Infrastructure). POR QUÉ
    /// aquí y no en Application: la regla "¿hay carpeta de entrada?" depende de la máquina y de appsettings,
    /// y Application no debe saber de eso. El controlador comprueba la ruta y luego delega en el caso de uso.
    /// </summary>
    public NotesController(INoteService notes, IVaultExportService vaultExport, IOptions<VaultSettings> vaultSettings)
    {
        _notes = notes;
        _vaultExport = vaultExport;
        _vaultSettings = vaultSettings.Value;
    }

    [HttpGet("topics/{topicId:guid}/notes")]
    [ProducesResponseType(typeof(List<NoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<NoteDto>>> GetByTopic(Guid topicId, CancellationToken ct) =>
        Ok(await _notes.GetByTopicAsync(topicId, ct));

    /// <summary>change polish-ui-and-ux (D6): notas de todos los temas de una materia, con el nombre del tema.</summary>
    [HttpGet("subjects/{subjectId:guid}/notes")]
    [ProducesResponseType(typeof(List<NoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<NoteDto>>> GetBySubject(Guid subjectId, CancellationToken ct) =>
        Ok(await _notes.GetBySubjectAsync(subjectId, ct));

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

    /// <summary>A2b (spec note-resource): los Recursos de las notas del tema, como Markdown para copiar.</summary>
    [HttpGet("topics/{topicId:guid}/resources")]
    [ProducesResponseType(typeof(ResourcesMarkdownDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResourcesMarkdownDto>> GetTopicResources(Guid topicId, CancellationToken ct) =>
        Ok(await _notes.GetResourcesByTopicAsync(topicId, ct));

    /// <summary>A2b (spec note-resource): los Recursos de las notas de TODOS los temas de la materia.</summary>
    [HttpGet("subjects/{subjectId:guid}/resources")]
    [ProducesResponseType(typeof(ResourcesMarkdownDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResourcesMarkdownDto>> GetSubjectResources(Guid subjectId, CancellationToken ct) =>
        Ok(await _notes.GetResourcesBySubjectAsync(subjectId, ct));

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

    // ------------------- Puente al vault (Fase 1): exportación manual -------------------

    /// <summary>
    /// Deposita la nota en la carpeta de entrada del vault (disparo MANUAL, unidireccional).
    ///
    /// CONCEPTO: el endpoint traduce el resultado del caso de uso a HTTP. POR QUÉ esta forma:
    /// <list type="bullet">
    /// <item>200 "Escrito" / "SinCambios": el envío terminó (con o sin reescritura de archivo);</item>
    /// <item>409 Conflict: la compuerta está cerrada (hay tarjetas sin aprobar). Es un conflicto con el
    ///   ESTADO de la nota, no un dato mal formado, así que se usa el mismo código que la API ya emplea
    ///   para "no se puede hacer ahora" (ver ConflictException);</item>
    /// <item>422 Unprocessable Entity: falta configurar la carpeta de entrada. Es un problema de
    ///   CONFIGURACIÓN del servidor y no del cuerpo de la petición: la sintaxis es correcta pero no se
    ///   puede procesar hasta que Irving configure <c>Vault:InboxPath</c>.</item>
    /// </list>
    /// La exportación NO toca rachas, estadísticas ni pomodoros: este controlador no recibe esos servicios.
    /// </summary>
    [HttpPost("notes/{id:guid}/vault-export")]
    [ProducesResponseType(typeof(VaultExportResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<VaultExportResultDto>> ExportToVault(Guid id, CancellationToken ct)
    {
        // CONCEPTO: comprobación previa de configuración (fail-fast). POR QUÉ antes del caso de uso: sin
        // carpeta escribible no hay nada que intentar, y el mensaje tiene que ser el de configuración, no
        // un error de E/S genérico al escribir.
        if (!_vaultSettings.IsConfigured)
        {
            return UnprocessableEntity(new
            {
                mensaje = "Falta configurar la carpeta de entrada del vault (sección Vault, InboxPath), " +
                          "o no se puede escribir en ella."
            });
        }

        // CONCEPTO: "ahora" se pasa como parámetro (no lo lee el servicio), igual que CalendarSynchronizer.
        // POR QUÉ: así el caso de uso es determinista y sus tests no dependen del reloj.
        var resultado = await _vaultExport.ExportAsync(id, DateTime.UtcNow, ct);

        return resultado switch
        {
            VaultExportOutcome.NotExportable => Conflict(new
            {
                mensaje = "La nota no se puede exportar: tiene tarjetas sin aprobar. Aprueba todas sus tarjetas primero."
            }),
            VaultExportOutcome.Unchanged => Ok(new VaultExportResultDto("SinCambios")),
            _ => Ok(new VaultExportResultDto("Escrito")),
        };
    }
}
