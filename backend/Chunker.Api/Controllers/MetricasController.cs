using Chunker.Application.DTOs.Metrics;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// Métricas estimado-vs-real por materia/proyecto (PRD Fase 8.4). Solo lectura:
/// el tiempo real nunca se captura a mano, se DERIVA de las sesiones completadas.
/// </summary>
[ApiController]
[Route("api/metricas")]
[Authorize]
public class MetricasController : ControllerBase
{
    private readonly IMetricsService _metricas;

    public MetricasController(IMetricsService metricas) => _metricas = metricas;

    [HttpGet("{subjectId:guid}")]
    [ProducesResponseType(typeof(MetricsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MetricsDto>> Get(Guid subjectId, CancellationToken ct) =>
        Ok(await _metricas.GetBySubjectAsync(subjectId, ct));
}
