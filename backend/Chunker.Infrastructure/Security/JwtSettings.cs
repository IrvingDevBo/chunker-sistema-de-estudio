namespace Chunker.Infrastructure.Security;

/// <summary>
/// CONCEPTO: Patrón Options de .NET.
/// Clase POCO que espeja la sección "Jwt" de appsettings.json. El contenedor
/// la llena automáticamente (services.Configure&lt;JwtSettings&gt;) y quien la
/// necesita recibe IOptions&lt;JwtSettings&gt; por DI: configuración tipada, sin
/// "magic strings" repartidos por el código.
/// </summary>
public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;

    // Clave simétrica de firma. Para USO LOCAL va en appsettings.json;
    // en un despliegue real iría en variables de entorno o un secret manager.
    public string Key { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; } = 480;
}
