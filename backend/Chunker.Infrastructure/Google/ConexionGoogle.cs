using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Application.DTOs.Google;
using Chunker.Application.Interfaces;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Calendar.v3;
using Google.Apis.Util.Store;
using Microsoft.Extensions.Options;

namespace Chunker.Infrastructure.Google;

/// <summary>
/// Flujo OAuth 2.0 con Google y custodia del token (Fase 9.2).
///
/// CÓMO FUNCIONA OAUTH AQUÍ, en corto: Chunker nunca ve tu contraseña. Te manda
/// a una pantalla de Google donde tú autorizas; Google devuelve al navegador un
/// "code" de un solo uso a nuestra URL local; Chunker canjea ese code por dos
/// piezas: un access token (caduca en ~1 hora) y un REFRESH token (duradero).
/// Solo se guarda el refresh token, cifrado: con él se pide un access token
/// nuevo cada vez que hace falta, sin volver a molestarte.
///
/// Detalles que importan:
/// - `access_type=offline` es lo que hace que Google entregue refresh token.
/// - `prompt=consent` fuerza la pantalla de permiso; sin él, en una segunda
///   autorización Google puede NO devolver refresh token y quedaríamos sin
///   forma de renovar.
/// - El `state` viaja de ida y vuelta para comprobar que el callback responde a
///   una petición que salió de aquí (protección CSRF).
/// </summary>
public class ConexionGoogle : IConexionGoogle
{
    /// <summary>
    /// Permisos pedidos, deliberadamente mínimos:
    /// - `calendar.app.created`: la app solo administra el calendario que ELLA
    ///   crea. No puede ver ni tocar tus otros calendarios.
    /// - `openid` + `email`: solo para saber con qué cuenta te conectaste y
    ///   poder mostrarlo en Ajustes. No dan acceso a ningún dato más.
    /// </summary>
    private static readonly string[] Scopes =
    [
        "https://www.googleapis.com/auth/calendar.app.created",
        "openid",
        "email",
    ];

    private readonly GoogleSettings _settings;
    private readonly AlmacenEstadoGoogle _almacen;
    private readonly IHttpClientFactory _httpFactory;

    public ConexionGoogle(
        IOptions<GoogleSettings> settings,
        AlmacenEstadoGoogle almacen,
        IHttpClientFactory httpFactory)
    {
        _settings = settings.Value;
        _almacen = almacen;
        _httpFactory = httpFactory;
    }

    public bool EstaConfigurado => _settings.EstaConfigurado;

    public async Task<EstadoGoogleDto> GetEstadoAsync(CancellationToken ct = default)
    {
        if (!EstaConfigurado)
            return new EstadoGoogleDto(false, false, null, false);

        var estado = await _almacen.LeerAsync(ct);
        return new EstadoGoogleDto(true, estado.Conectado, estado.Email, estado.EnvioNocturno);
    }

    public string ConstruirUrlConsentimiento(string state)
    {
        var flujo = CrearFlujo();
        var peticion = flujo.CreateAuthorizationCodeRequest(_settings.RedirectUri);
        peticion.State = state;
        return peticion.Build().ToString();
    }

    public async Task<string?> CompletarConexionAsync(string code, CancellationToken ct = default)
    {
        var flujo = CrearFlujo();
        var token = await flujo.ExchangeCodeForTokenAsync(
            userId: "chunker", code, _settings.RedirectUri, ct);

        if (string.IsNullOrWhiteSpace(token.RefreshToken))
            throw new InvalidOperationException(
                "Google no devolvió un token duradero. Revoca el acceso de Chunker en tu cuenta " +
                "de Google y vuelve a conectar.");

        // El email viaja dentro del id_token (por eso se pidió el scope 'email').
        var email = LeerEmailDelIdToken(token.IdToken);

        var estado = await _almacen.LeerAsync(ct);
        estado.RefreshToken = token.RefreshToken;
        estado.Email = email;
        // Al reconectar puede ser otra cuenta: el calendario anterior ya no sirve.
        estado.CalendarioId = null;
        await _almacen.GuardarAsync(estado, ct);

        return email;
    }

    public async Task DesconectarAsync(CancellationToken ct = default)
    {
        var estado = await _almacen.LeerAsync(ct);

        // Revocar en Google ANTES de borrar el archivo: si se borrara primero y
        // fallara la revocación, el permiso quedaría vivo en la cuenta sin que
        // Chunker pudiera retirarlo.
        if (!string.IsNullOrWhiteSpace(estado.RefreshToken))
        {
            try
            {
                var http = _httpFactory.CreateClient();
                await http.PostAsync(
                    $"https://oauth2.googleapis.com/revoke?token={Uri.EscapeDataString(estado.RefreshToken)}",
                    content: null, ct);
            }
            catch (HttpRequestException)
            {
                // Sin internet no se puede revocar; se borra igual localmente
                // para que el usuario quede desconectado de esta máquina.
            }
        }

        await _almacen.BorrarAsync();
    }

    public async Task SetEnvioNocturnoAsync(bool activo, CancellationToken ct = default)
    {
        var estado = await _almacen.LeerAsync(ct);
        estado.EnvioNocturno = activo;
        await _almacen.GuardarAsync(estado, ct);
    }

    /// <summary>
    /// Credencial lista para llamar a la API: parte del refresh token guardado
    /// y renueva el access token sola cuando caduca.
    /// </summary>
    internal async Task<UserCredential?> ObtenerCredencialAsync(CancellationToken ct = default)
    {
        if (!EstaConfigurado) return null;

        var estado = await _almacen.LeerAsync(ct);
        if (!estado.Conectado) return null;

        var flujo = CrearFlujo();
        var token = new TokenResponse { RefreshToken = estado.RefreshToken };
        return new UserCredential(flujo, "chunker", token);
    }

    /// <summary>Lectura/escritura del estado guardado. Públicas porque las usa el envío nocturno (capa Api).</summary>
    public Task<EstadoGoogle> LeerEstadoAsync(CancellationToken ct = default) => _almacen.LeerAsync(ct);
    public Task GuardarEstadoAsync(EstadoGoogle estado, CancellationToken ct = default) =>
        _almacen.GuardarAsync(estado, ct);

    private GoogleAuthorizationCodeFlow CrearFlujo() => new(new GoogleAuthorizationCodeFlow.Initializer
    {
        ClientSecrets = new ClientSecrets
        {
            ClientId = _settings.ClientId,
            ClientSecret = _settings.ClientSecret,
        },
        Scopes = Scopes,
        // NullDataStore: la librería no guarda nada por su cuenta — la custodia
        // del token es NUESTRA (cifrada, en AlmacenEstadoGoogle).
        DataStore = new NullDataStore(),
        // Pide token duradero y fuerza la pantalla de consentimiento.
        Prompt = "consent",
    });

    /// <summary>
    /// Saca el email del id_token (un JWT). Solo se lee el payload: la firma no
    /// se valida porque el token viene directamente de Google por HTTPS en el
    /// intercambio del código, no de un tercero.
    /// </summary>
    private static string? LeerEmailDelIdToken(string? idToken)
    {
        if (string.IsNullOrWhiteSpace(idToken)) return null;
        try
        {
            var partes = idToken.Split('.');
            if (partes.Length < 2) return null;

            var payload = partes[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

            using var doc = JsonDocument.Parse(Convert.FromBase64String(payload));
            return doc.RootElement.TryGetProperty("email", out var email) ? email.GetString() : null;
        }
        catch
        {
            return null; // sin email la conexión sigue siendo válida
        }
    }
}
