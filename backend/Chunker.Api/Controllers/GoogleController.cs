using System.Collections.Concurrent;
using System.Security.Cryptography;
using Chunker.Application.DTOs.Google;
using Chunker.Application.Interfaces;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// Puente con Google Calendar (PRD Fase 9): conectar, desconectar y empujar
/// los repasos. Una sola vía — Chunker escribe en SU calendario y nunca lee el
/// tuyo.
/// </summary>
[ApiController]
[Route("api/google")]
[Authorize]
public class GoogleController : ControllerBase
{
    /// <summary>
    /// Valores `state` emitidos y aún sin usar. El callback llega SIN el JWT
    /// (lo abre Google en el navegador), así que este valor de un solo uso es
    /// lo que demuestra que la respuesta corresponde a un "Conectar" que salió
    /// de aquí, y no a un enlace que alguien te hizo abrir (CSRF).
    /// En memoria a propósito: si el servidor se reinicia a mitad del flujo, lo
    /// correcto es que haya que empezar de nuevo.
    /// </summary>
    private static readonly ConcurrentDictionary<string, DateTime> _estadosPendientes = new();

    private readonly IConexionGoogle _conexion;
    private readonly ISincronizadorCalendario _sincronizador;
    private readonly ILogger<GoogleController> _logger;

    public GoogleController(
        IConexionGoogle conexion,
        ISincronizadorCalendario sincronizador,
        ILogger<GoogleController> logger)
    {
        _conexion = conexion;
        _sincronizador = sincronizador;
        _logger = logger;
    }

    /// <summary>¿Hay credenciales? ¿Hay cuenta conectada? ¿Envío nocturno encendido?</summary>
    [HttpGet("estado")]
    [ProducesResponseType(typeof(EstadoGoogleDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<EstadoGoogleDto>> GetEstado(CancellationToken ct) =>
        Ok(await _conexion.GetEstadoAsync(ct));

    /// <summary>
    /// Devuelve la URL de la pantalla de consentimiento. El frontend redirige
    /// el navegador ahí (no se hace un redirect desde fetch: el navegador debe
    /// NAVEGAR a Google, no pedirlo por XHR).
    /// </summary>
    [HttpGet("conectar")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public ActionResult<object> Conectar()
    {
        if (!_conexion.EstaConfigurado)
            return Conflict(new { mensaje = "Google Calendar no está configurado en este servidor." });

        LimpiarEstadosViejos();
        var state = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        _estadosPendientes[state] = DateTime.UtcNow;

        return Ok(new { url = _conexion.ConstruirUrlConsentimiento(state) });
    }

    /// <summary>
    /// Vuelta desde Google. ANÓNIMO por necesidad: lo abre el navegador tras el
    /// consentimiento y no lleva el JWT. Lo que autoriza esta llamada es el
    /// `state` de un solo uso emitido en /conectar.
    /// </summary>
    [HttpGet("callback")]
    [AllowAnonymous]
    public async Task<IActionResult> Callback(
        [FromQuery] string? code, [FromQuery] string? state, [FromQuery] string? error,
        CancellationToken ct)
    {
        // El usuario canceló en la pantalla de Google.
        if (!string.IsNullOrEmpty(error))
            return Redirect("/ajustes?google=cancelado");

        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state) ||
            !_estadosPendientes.TryRemove(state, out _))
        {
            _logger.LogWarning("Callback de Google con state inválido o ausente.");
            return Redirect("/ajustes?google=error");
        }

        try
        {
            await _conexion.CompletarConexionAsync(code, ct);
            return Redirect("/ajustes?google=conectado");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fallo al canjear el código de Google.");
            return Redirect("/ajustes?google=error");
        }
    }

    [HttpPost("desconectar")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Desconectar(CancellationToken ct)
    {
        await _conexion.DesconectarAsync(ct);
        return NoContent();
    }

    /// <summary>Empuja los repasos de los próximos 14 días y devuelve el resumen.</summary>
    [HttpPost("sincronizar")]
    [ProducesResponseType(typeof(ResumenSincronizacionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ResumenSincronizacionDto>> Sincronizar(CancellationToken ct)
    {
        var estado = await _conexion.GetEstadoAsync(ct);
        // Mensaje claro en vez de un 500 cuando no hay conexión (criterio 9.2).
        if (!estado.Configurado)
            return Conflict(new { mensaje = "Google Calendar no está configurado en este servidor." });
        if (!estado.Conectado)
            return Conflict(new { mensaje = "No hay una cuenta de Google conectada. Conéctala en Ajustes." });

        return Ok(await _sincronizador.SincronizarAsync(DateTime.UtcNow, ct));
    }

    /// <summary>Enciende/apaga el envío automático nocturno (9.4).</summary>
    [HttpPost("envio-nocturno")]
    [ProducesResponseType(typeof(EstadoGoogleDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<EstadoGoogleDto>> SetEnvioNocturno(
        EnvioNocturnoDto dto, CancellationToken ct)
    {
        await _conexion.SetEnvioNocturnoAsync(dto.Activo, ct);
        return Ok(await _conexion.GetEstadoAsync(ct));
    }

    /// <summary>Los `state` no usados caducan: no deben acumularse indefinidamente.</summary>
    private static void LimpiarEstadosViejos()
    {
        var limite = DateTime.UtcNow.AddMinutes(-15);
        foreach (var (clave, emitido) in _estadosPendientes)
            if (emitido < limite) _estadosPendientes.TryRemove(clave, out _);
    }
}
