using Chunker.Application.DTOs.Reminders;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// Recordatorios (PRD Fase 5.2): la "señal (cue)" del modelo de hábitos del
/// curso. CRUD estándar; a lo sumo uno por tipo (POST duplicado → 409).
/// </summary>
[ApiController]
[Route("api/reminders")]
[Authorize]
public class RemindersController : ControllerBase
{
    private readonly IReminderService _reminders;

    public RemindersController(IReminderService reminders) => _reminders = reminders;

    [HttpGet]
    [ProducesResponseType(typeof(List<ReminderDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ReminderDto>>> GetAll(CancellationToken ct) =>
        Ok(await _reminders.GetAllAsync(ct));

    [HttpPost]
    [ProducesResponseType(typeof(ReminderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReminderDto>> Create(CreateReminderDto dto, CancellationToken ct)
    {
        var creado = await _reminders.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetAll), null, creado);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ReminderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReminderDto>> Update(Guid id, UpdateReminderDto dto, CancellationToken ct) =>
        Ok(await _reminders.UpdateAsync(id, dto, ct));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _reminders.DeleteAsync(id, ct);
        return NoContent();
    }
}
