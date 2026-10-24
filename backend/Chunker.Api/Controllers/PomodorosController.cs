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
    /// de duplicar la tabla: existe UNA sola vez, en BreakCalculator.
    /// </summary>
    [HttpGet("descanso")]
    [ProducesResponseType(typeof(SuggestedBreakDto), StatusCodes.Status200OK)]
    public ActionResult<SuggestedBreakDto> GetBreak([FromQuery] int workedSec) =>
        Ok(_pomodoros.CalculateBreak(workedSec));

    /// <summary>
    /// Tarea 3.7/3.8 (design.md D5/D6): el ciclo activo del usuario (EnCurso,
    /// Pausado o PendienteDeCierre) para que `/estudiar` decida, al entrar, si
    /// hay que reanudar un timer o forzar la resolución de un pendiente. 204
    /// si no hay ningún ciclo activo. Ruta en español, mismo precedente que
    /// GET /pomodoros/descanso.
    /// </summary>
    [HttpGet("pendiente")]
    [ProducesResponseType(typeof(PomodoroSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<PomodoroSessionDto>> GetPending(CancellationToken ct)
    {
        var dto = await _pomodoros.GetPendingAsync(ct);
        return dto is null ? NoContent() : Ok(dto);
    }

    /// <summary>
    /// Tarea 3.7/3.8 (design.md D6): resuelve un pendiente de cierre SIN crear
    /// nota — el camino "cerrar sin nota" del Requirement "Resolución
    /// obligatoria". El camino "con nota" reusa POST /{id}/complete (ya
    /// acepta PendienteDeCierre). Deja el ciclo Incompleto; 409 si la sesión
    /// no está PendienteDeCierre.
    /// </summary>
    [HttpPost("{id:guid}/close-without-note")]
    [ProducesResponseType(typeof(PomodoroSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PomodoroSessionDto>> CloseWithoutNote(
        Guid id, CancellationToken ct) =>
        Ok(await _pomodoros.CloseWithoutNoteAsync(id, ct));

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

    /// <summary>
    /// Pausa un ciclo en curso (tarea 3.3/3.4, design.md D6). Es una pausa
    /// SUAVE y reanudable, distinta de cancelar: el ciclo sigue vivo, solo
    /// corta el reloj hasta que el usuario vuelva (con un límite, ver resume).
    /// </summary>
    [HttpPost("{id:guid}/pause")]
    [ProducesResponseType(typeof(PomodoroSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PomodoroSessionDto>> Pause(
        Guid id, CancellationToken ct) =>
        Ok(await _pomodoros.PauseAsync(id, ct));

    /// <summary>
    /// Reanuda un ciclo pausado (tarea 3.3/3.4, design.md D3/D6). Si el límite
    /// de pausa ya se superó, el ciclo no vuelve a correr: queda en
    /// PendienteDeCierre y el DTO devuelto ya refleja ese estado, para que el
    /// frontend sepa que hay un pendiente que resolver en vez de un timer.
    /// </summary>
    [HttpPost("{id:guid}/resume")]
    [ProducesResponseType(typeof(PomodoroSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PomodoroSessionDto>> Resume(
        Guid id, CancellationToken ct) =>
        Ok(await _pomodoros.ResumeAsync(id, ct));

    /// <summary>
    /// Termina un ciclo por la salida de EMERGENCIA (tarea 3.5/3.6, design.md
    /// D4/D6). A diferencia de pausar, esto no es reanudable: el bloque queda
    /// PendienteDeCierre a la espera de que el usuario lo resuelva (crear nota
    /// o cerrar sin nota), pero NO se pierde el tiempo de foco ya hecho. Válido
    /// desde EnCurso o Pausado; un ciclo ya cerrado devuelve 409.
    /// </summary>
    [HttpPost("{id:guid}/terminate")]
    [ProducesResponseType(typeof(PomodoroSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PomodoroSessionDto>> Terminate(
        Guid id, CancellationToken ct) =>
        Ok(await _pomodoros.TerminateAsync(id, ct));

    /// <summary>
    /// G4 (design.md D3): cancela el foco y lo cierra en el servidor. Desde EnCurso o
    /// Pausado pasa a Cancelado; un ciclo ya cerrado o cancelado devuelve 409.
    /// </summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(PomodoroSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PomodoroSessionDto>> Cancel(
        Guid id, CancellationToken ct) =>
        Ok(await _pomodoros.CancelAsync(id, ct));
}
