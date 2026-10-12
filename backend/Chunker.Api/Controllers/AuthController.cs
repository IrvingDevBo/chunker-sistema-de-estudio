using Chunker.Application.DTOs.Auth;
using Chunker.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Chunker.Api.Controllers;

/// <summary>
/// CONCEPTO: Controller "delgado" (thin controller) de Web API.
/// El controller solo traduce HTTP ↔ casos de uso: recibe el DTO del body,
/// invoca al servicio de Application y devuelve el resultado con el código
/// HTTP correcto. CERO lógica de negocio aquí — si un if de negocio aparece
/// en un controller, pertenece a un servicio.
/// [ApiController] activa binding automático del JSON y respuestas 400
/// estándar; [Route] define el prefijo /api/auth por convención del nombre.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    // DI por constructor: ASP.NET resuelve IAuthService → AuthService con
    // todo su grafo de dependencias (repos, hasher, JWT, validadores).
    public AuthController(IAuthService auth) => _auth = auth;

    /// <summary>Crea una cuenta y devuelve el token JWT.</summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponseDto>> Register(
        RegisterRequestDto request, CancellationToken ct) =>
        Ok(await _auth.RegisterAsync(request, ct));

    /// <summary>Valida credenciales y devuelve el token JWT.</summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponseDto>> Login(
        LoginRequestDto request, CancellationToken ct) =>
        Ok(await _auth.LoginAsync(request, ct));
}
