using Chunker.Application.DTOs.Stats;
using Chunker.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// Seguimiento (PRD §5.7): racha, pomodoros, notas/tarjetas y repaso de hoy.
/// Nota: consume IStatsRepository directamente — es lectura pura de
/// agregados sin reglas de negocio, un servicio intermedio solo delegaría.
/// </summary>
[ApiController]
[Route("api/stats")]
[Authorize]
public class StatsController : ControllerBase
{
    private readonly IStatsRepository _stats;

    public StatsController(IStatsRepository stats) => _stats = stats;

    [HttpGet]
    [ProducesResponseType(typeof(StatsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StatsDto>> Get(CancellationToken ct) =>
        Ok(await _stats.GetStatsAsync(DateTime.UtcNow, ct: ct));
}
