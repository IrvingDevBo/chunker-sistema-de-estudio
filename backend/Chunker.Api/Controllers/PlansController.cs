using Chunker.Application.DTOs.Plans;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// Planner nocturno (PRD Fase 5.3): plan de estudio de 1–3 temas por día.
/// GET /today devuelve el plan de hoy (o 204 si no hay); el resto es CRUD.
/// </summary>
[ApiController]
[Route("api/plans")]
[Authorize]
public class PlansController : ControllerBase
{
    private readonly IPlanService _plans;

    public PlansController(IPlanService plans) => _plans = plans;

    /// <summary>Plan de hoy; 204 No Content si aún no se ha creado.</summary>
    [HttpGet("today")]
    [ProducesResponseType(typeof(PlanDiarioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<PlanDiarioDto>> GetToday(CancellationToken ct)
    {
        var plan = await _plans.GetTodayAsync(ct);
        return plan is null ? NoContent() : Ok(plan);
    }

    /// <summary>Plan de una fecha concreta (YYYY-MM-DD); 204 si no existe.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PlanDiarioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<PlanDiarioDto>> GetByFecha([FromQuery] DateOnly fecha, CancellationToken ct)
    {
        var plan = await _plans.GetByFechaAsync(fecha, ct);
        return plan is null ? NoContent() : Ok(plan);
    }

    [HttpPost]
    [ProducesResponseType(typeof(PlanDiarioDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PlanDiarioDto>> Create(CreatePlanDto dto, CancellationToken ct)
    {
        var creado = await _plans.CreateAsync(dto, ct);
        return CreatedAtAction(nameof(GetByFecha), new { fecha = creado.Fecha }, creado);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(PlanDiarioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PlanDiarioDto>> Update(Guid id, UpdatePlanDto dto, CancellationToken ct) =>
        Ok(await _plans.UpdateAsync(id, dto, ct));

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _plans.DeleteAsync(id, ct);
        return NoContent();
    }
}
