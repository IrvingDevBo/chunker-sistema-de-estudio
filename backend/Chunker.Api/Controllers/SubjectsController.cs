using Chunker.Application.DTOs.Subjects;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// CRUD de materias. CONCEPTO: [Authorize] a nivel de CLASE — ningún endpoint
/// de este controller responde sin un JWT válido en el header
/// "Authorization: Bearer &lt;token&gt;". El middleware de autenticación
/// (UseAuthentication en Program.cs) valida firma, emisor, audiencia y
/// expiración ANTES de que la request llegue aquí; si falla → 401 automático.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SubjectsController : ControllerBase
{
    private readonly ISubjectService _subjects;

    public SubjectsController(ISubjectService subjects) => _subjects = subjects;

    [HttpGet]
    public async Task<ActionResult<List<SubjectDto>>> GetAll(CancellationToken ct) =>
        Ok(await _subjects.GetAllAsync(ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SubjectDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubjectDto>> GetById(Guid id, CancellationToken ct) =>
        Ok(await _subjects.GetByIdAsync(id, ct));

    [HttpPost]
    [ProducesResponseType(typeof(SubjectDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SubjectDto>> Create(CreateSubjectDto dto, CancellationToken ct)
    {
        var creado = await _subjects.CreateAsync(dto, ct);
        // 201 Created + header Location apuntando al recurso nuevo (REST).
        return CreatedAtAction(nameof(GetById), new { id = creado.Id }, creado);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(SubjectDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubjectDto>> Update(
        Guid id, UpdateSubjectDto dto, CancellationToken ct) =>
        Ok(await _subjects.UpdateAsync(id, dto, ct));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _subjects.DeleteAsync(id, ct);
        return NoContent();
    }

    /// <summary>Pausar una materia (B1): motivo y fecha de fin opcionales; no cambia ninguna fecha de repaso.</summary>
    [HttpPost("{id:guid}/pause")]
    [ProducesResponseType(typeof(SubjectDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubjectDto>> Pause(Guid id, PauseSubjectDto dto, CancellationToken ct) =>
        Ok(await _subjects.PauseAsync(id, dto, ct));

    /// <summary>Retomar una materia (B1): activa si las vencidas caben en el tope, o en regreso escalonado si no.</summary>
    [HttpPost("{id:guid}/resume")]
    [ProducesResponseType(typeof(SubjectDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubjectDto>> Resume(Guid id, CancellationToken ct) =>
        Ok(await _subjects.ResumeAsync(id, ct));
}
