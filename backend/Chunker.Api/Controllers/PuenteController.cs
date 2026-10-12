using Chunker.Application.DTOs.Puente;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// El puente hacia el planificador externo (PRD Fase 10).
///
/// UN SOLO ENDPOINT DE LECTURA, dos mitades: qué pasó hoy (evidencia) y qué
/// convendría hacer mañana (sugerencias, con su porqué en texto).
///
/// FRONTERA: Chunker SUGIERE y da evidencia; el planificador DECIDE. Aquí no
/// hay ni un endpoint de escritura: el planificador nunca modifica Chunker, y
/// Chunker no sabe (ni le importa) si una sugerencia fue aceptada o descartada.
/// El modelo es PULL — el planificador consulta cuando quiere; no hay webhooks
/// ni notificaciones hacia él.
///
/// Autenticación: el mismo JWT que el resto de la API. El planificador hace
/// POST /auth/login, cachea el token y reintenta ante 401.
/// </summary>
[ApiController]
[Route("api/puente")]
[Authorize]
public class PuenteController : ControllerBase
{
    /// <summary>Versión del CONTRATO, no de la app: solo cambia si el JSON cambia de forma incompatible.</summary>
    private const string VersionContrato = "1.0";

    private readonly IEvidenciaService _evidencia;
    private readonly ISugerenciaService _sugerencias;

    public PuenteController(IEvidenciaService evidencia, ISugerenciaService sugerencias)
    {
        _evidencia = evidencia;
        _sugerencias = sugerencias;
    }

    /// <summary>
    /// Evidencia de un día y sugerencias para otro. Sin parámetros: evidencia
    /// de HOY y sugerencias para MAÑANA, ambas en fecha LOCAL.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PuenteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PuenteDto>> Get(
        [FromQuery] DateOnly? evidenciaDe,
        [FromQuery] DateOnly? sugerenciasPara,
        [FromQuery] bool incluirEvidencia = true,
        [FromQuery] bool incluirSugerencias = true,
        CancellationToken ct = default)
    {
        if (!incluirEvidencia && !incluirSugerencias)
            return BadRequest(new { mensaje = "Pide al menos una de las dos mitades." });

        // "Hoy" es el día natural de una persona: fecha LOCAL, no UTC.
        var hoy = DateOnly.FromDateTime(DateTime.Now);
        var diaEvidencia = evidenciaDe ?? hoy;
        var diaSugerencias = sugerenciasPara ?? hoy.AddDays(1);

        if (diaEvidencia > hoy)
            return BadRequest(new { mensaje = "No se puede pedir evidencia de un día futuro: aún no ha pasado." });
        if (diaSugerencias < hoy)
            return BadRequest(new { mensaje = "No tiene sentido pedir sugerencias para un día que ya pasó." });

        var evidencia = incluirEvidencia ? await _evidencia.GetAsync(diaEvidencia, ct) : null;
        var sugerencias = incluirSugerencias ? await _sugerencias.GetAsync(diaSugerencias, ct) : null;

        return Ok(new PuenteDto(DateTimeOffset.Now, VersionContrato, evidencia, sugerencias));
    }
}
