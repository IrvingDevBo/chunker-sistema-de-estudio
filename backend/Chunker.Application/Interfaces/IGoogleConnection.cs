using Chunker.Application.DTOs.Google;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Puerto de la CONEXIÓN con Google (Fase 9): el flujo OAuth y la custodia del
/// refresh token. Igual que <see cref="ICalendarProvider"/>, Application solo
/// declara lo que necesita; el cómo (Google.Apis.Auth, cifrado en disco) vive
/// en Infrastructure.
///
/// El refresh token NO es una entidad ni vive en la base de datos: se guarda
/// cifrado en un archivo aparte. Así, un respaldo o una copia de chunker.db
/// jamás lleva dentro una credencial de tu cuenta de Google.
/// </summary>
public interface IGoogleConnection
{
    /// <summary>¿Hay credenciales de OAuth en la configuración del servidor?</summary>
    bool IsConfigured { get; }

    Task<GoogleStatusDto> GetStatusAsync(CancellationToken ct = default);

    /// <summary>
    /// URL de la pantalla de consentimiento de Google. El <paramref name="state"/>
    /// es un valor de un solo uso que vuelve en el callback: sirve para
    /// comprobar que la respuesta corresponde a una petición que salió de aquí
    /// (protección CSRF del flujo OAuth).
    /// </summary>
    string BuildConsentUrl(string state);

    /// <summary>Canjea el código por tokens, los guarda cifrados y devuelve el email.</summary>
    Task<string?> CompleteConnectionAsync(string code, CancellationToken ct = default);

    /// <summary>Revoca el permiso en Google y borra el token local.</summary>
    Task DisconnectAsync(CancellationToken ct = default);

    /// <summary>Enciende o apaga el envío automático nocturno (se guarda junto al token).</summary>
    Task SetNightlyDispatchAsync(bool activo, CancellationToken ct = default);
}
