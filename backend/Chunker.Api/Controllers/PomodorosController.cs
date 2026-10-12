using Chunker.Application.DTOs.Pomodoros;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Chunker.Api.Controllers;

/// <summary>
/// Ciclo Pomodoro. Nótese que "complete" es un POST a una sub-ruta y no un
/// PUT del recurso: completar es una ACCIÓN de negocio con reglas (no se
/// puede completar dos veces), no una edición libre de campos.
/// </summary>
[ApiController]
[Route("api/pomodoros")]
[Authorize]
public class PomodorosController : ControllerBase
{
    private readonly IPomodoroService _pomodoros;

    public PomodorosController(IPomodoroService pomodoros) => _pomodoros = pomodoros;

    /// <summary>Inicia un ciclo (registra StartedAt; el timer corre en el frontend).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(PomodoroSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PomodoroSessionDto>> Start(
        StartPomodoroDto dto, CancellationToken ct) =>
        Ok(await _pomodoros.StartAsync(dto, ct));

    /// <summary>
    /// Marca el ciclo como completado (fin de la fase sin pantalla). Fase 7.3:
    /// acepta opcionalmente las duraciones reales `{ focoRealSeg, notasRealSeg }`.
    /// El cuerpo es OPCIONAL: un cliente que no las mande sigue funcionando.
    /// </summary>
    [HttpPost("{id:guid}/complete")]
    [ProducesResponseType(typeof(PomodoroSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PomodoroSessionDto>> Complete(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CompletePomodoroDto? dto,
        CancellationToken ct) =>
        Ok(await _pomodoros.CompleteAsync(id, dto, ct));

    /// <summary>
    /// Fase 7.4: descanso sugerido (tabla Flowtime) para los segundos trabajados.
    /// El frontend lo consulta al terminar las notas en modo cronómetro, en vez
    /// de duplicar la tabla: existe UNA sola vez, en CalculadoraDescanso.
    /// </summary>
    [HttpGet("descanso")]
    [ProducesResponseType(typeof(DescansoSugeridoDto), StatusCodes.Status200OK)]
    public ActionResult<DescansoSugeridoDto> GetDescanso([FromQuery] int trabajadoSeg) =>
        Ok(_pomodoros.CalcularDescanso(trabajadoSeg));

    /// <summary>Anota un pensamiento intruso (bandeja de distracciones).</summary>
    [HttpPost("{id:guid}/distractions")]
    [ProducesResponseType(typeof(DistractionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DistractionDto>> AddDistraction(
        Guid id, CreateDistractionDto dto, CancellationToken ct) =>
        Ok(await _pomodoros.AddDistractionAsync(id, dto, ct));

    [HttpGet("{id:guid}/distractions")]
    [ProducesResponseType(typeof(List<DistractionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<DistractionDto>>> GetDistractions(
        Guid id, CancellationToken ct) =>
        Ok(await _pomodoros.GetDistractionsAsync(id, ct));
}
