namespace Chunker.Infrastructure.Google;

/// <summary>
/// Credenciales y rutas del puente con Google (Fase 9), leídas por el patrón
/// Options desde la sección "Google" de la configuración.
///
/// ⚠️ ESTAS CREDENCIALES NO VAN AL REPOSITORIO. Se ponen en
/// appsettings.Production.json (el del servicio), en User Secrets durante el
/// desarrollo, o como variables de entorno. En el repo solo queda un ejemplo
/// con placeholders. Si faltan, la integración se muestra como "no configurada"
/// y el resto de Chunker funciona igual — nunca debe tumbar el arranque.
/// </summary>
public class GoogleSettings
{
    public const string SectionName = "Google";

    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>
    /// Debe coincidir EXACTAMENTE con la URI registrada en Google Cloud.
    /// Se deja fija en el puerto 5225 (el mismo en desarrollo y como servicio).
    /// </summary>
    public string RedirectUri { get; set; } = "http://localhost:5225/api/google/callback";

    /// <summary>Carpeta donde se guardan el token cifrado y las claves de cifrado.</summary>
    public string DatosPath { get; set; } = @"C:\chunker";

    /// <summary>Nombre del calendario dedicado que crea la app.</summary>
    public string NombreCalendario { get; set; } = "Chunker";

    public bool EstaConfigurado =>
        !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret);
}

/// <summary>
/// Lo que Chunker guarda de tu cuenta de Google. Vive cifrado en un archivo,
/// NUNCA en chunker.db: así una copia de la base de datos jamás contiene una
/// credencial. El calendarId se guarda aquí para no recrear el calendario en
/// cada arranque.
/// </summary>
public class EstadoGoogle
{
    public string? RefreshToken { get; set; }
    public string? Email { get; set; }
    public string? CalendarioId { get; set; }

    /// <summary>Casilla del envío automático nocturno (9.4). Por defecto apagada.</summary>
    public bool EnvioNocturno { get; set; }

    /// <summary>Último día en que corrió el envío automático (evita repetirlo).</summary>
    public DateOnly? UltimoEnvioAuto { get; set; }

    public bool Conectado => !string.IsNullOrWhiteSpace(RefreshToken);
}
