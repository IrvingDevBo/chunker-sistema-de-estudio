using System.Security.Claims;
using System.Text.Encodings.Web;
using Chunker.Api.Notifications;
using Chunker.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Chunker.Tests;

/// <summary>
/// Servidor de la API levantado EN MEMORIA para tests de endpoint (tests de integración).
///
/// CÓMO SE USA (para 2.5, 3.4, 4.4 y 4.5):
/// <code>
/// public class MiEndpointTests : IClassFixture&lt;ChunkerWebApplicationFactory&gt;
/// {
///     private readonly ChunkerWebApplicationFactory _fabrica;
///     public MiEndpointTests(ChunkerWebApplicationFactory fabrica) =&gt; _fabrica = fabrica;
///
///     [Fact]
///     public async Task Algo_Pasa_En_El_Endpoint()
///     {
///         await _fabrica.SeedAsync(db =&gt; { /* agregar entidades [TEST] */ return Task.CompletedTask; });
///         var cliente = _fabrica.CreateClient();   // sin token: la auth de prueba acepta todo
///         var respuesta = await cliente.GetAsync("/api/subjects");
///     }
/// }
/// </code>
/// Los datos se siembran con prefijo "[TEST]" y emails "*@test.local" (regla de datos de prueba).
///
/// QUÉ AISLA (cada punto evita tocar lo real):
/// (a) BASE: cada fábrica crea su propia base SQLite TEMPORAL (archivo en la carpeta temporal
///     del sistema, nombre único) y la inyecta como cadena "Default". Nunca C:\chunker ni chunker.db.
/// (b) ENTORNO "Testing": se mantiene el mismo entorno de verificación, así que
///     TestingDatabaseGuard (Program.cs) se ejecuta igual que en la verificación real: si la
///     base apuntara a la real, el arranque aborta. Es una segunda barrera, no un atajo.
/// (c) AUTH: el JWT se reemplaza por un esquema de prueba que siempre autentica a un usuario
///     de test (usuario@test.local); así [Authorize] no bloquea y no hace falta emitir tokens.
/// (d) SERVICIOS DE FONDO: se quita ReminderBackgroundService (dispararía toasts de Windows
///     y leería la hora real). DataProtection se redirige a una carpeta temporal en vez de
///     C:\chunker\keys.
///
/// CONCEPTO: IDisposable vía WebApplicationFactory; al terminar se cierran las conexiones
/// SQLite y se borra la carpeta temporal (la base es descartable por diseño).
/// </summary>
public sealed class ChunkerWebApplicationFactory : WebApplicationFactory<Program>
{
    private const string TestAuthScheme = "PruebaAutenticacion";

    private readonly string _carpetaTemporal;
    private readonly string _rutaBaseTemporal;

    /// <summary>
    /// Carpeta de entrada del vault de ESTA fábrica (dentro de la carpeta temporal, se borra al final).
    /// Los tests de exportación al vault la leen para comprobar qué se depositó.
    /// </summary>
    public string CarpetaVault { get; }

    public ChunkerWebApplicationFactory()
    {
        // Carpeta única por fábrica: aísla la base y las claves de DataProtection entre clases de test.
        _carpetaTemporal = Path.Combine(Path.GetTempPath(), "chunker-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_carpetaTemporal);
        _rutaBaseTemporal = Path.Combine(_carpetaTemporal, "chunker-test.db");

        // El vault de prueba es una carpeta temporal: nunca se toca la carpeta inbox real de Obsidian.
        CarpetaVault = Path.Combine(_carpetaTemporal, "vault-inbox");
        Directory.CreateDirectory(CarpetaVault);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // (a) Base temporal y carpeta de datos temporal (DataProtection y GoogleStateStore).
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_rutaBaseTemporal}");
        builder.UseSetting("Google:DatosPath", _carpetaTemporal);
        // (a') Carpeta de entrada del vault temporal (sección "Vault" del puente al vault).
        builder.UseSetting("Vault:InboxPath", CarpetaVault);

        // appsettings.json de la API no se copia al bin de los tests, así que la sección
        // 'Jwt' (obligatoria en Program.cs) se provee aquí. Son valores SOLO de prueba.
        builder.UseSetting("Jwt:Issuer", "ChunkerApi-Test");
        builder.UseSetting("Jwt:Audience", "ChunkerFrontend-Test");
        builder.UseSetting("Jwt:Key", "clave-solo-para-tests-chunker-0123456789abcdef");

        builder.ConfigureTestServices(services =>
        {
            // (d) Quitar SOLO el servicio de recordatorios; el resto de hosted services se conserva.
            var fondo = services
                .Where(d => d.ServiceType == typeof(IHostedService)
                         && d.ImplementationType == typeof(ReminderBackgroundService))
                .ToList();
            foreach (var descriptor in fondo)
                services.Remove(descriptor);

            // (c) Autenticación de prueba: el esquema por defecto pasa a ser el de prueba.
            services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, UsuarioPruebaHandler>(TestAuthScheme, _ => { });
            services.PostConfigure<AuthenticationOptions>(options =>
            {
                options.DefaultScheme = TestAuthScheme;
                options.DefaultAuthenticateScheme = TestAuthScheme;
                options.DefaultChallengeScheme = TestAuthScheme;
            });
        });
    }

    /// <summary>
    /// Siembra datos en la base temporal con un ámbito propio (el DbContext es scoped).
    /// Acceder a <c>Services</c> levanta el host, y con él Program.cs migra la base temporal.
    /// </summary>
    public async Task SeedAsync(Func<ChunkerDbContext, Task> seed)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        await seed(db);
        await db.SaveChangesAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;

        // Soltar las conexiones del pool antes de borrar el archivo (si no, Windows lo bloquea).
        SqliteConnection.ClearAllPools();
        try
        {
            if (Directory.Exists(_carpetaTemporal))
                Directory.Delete(_carpetaTemporal, recursive: true);
        }
        catch (IOException)
        {
            // Best effort: una carpeta temporal que no se pudo borrar no debe romper la suite.
        }
    }

    /// <summary>
    /// Handler de autenticación de prueba: cualquier request queda autenticada como el
    /// usuario de test (email usuario@test.local). CONCEPTO: esquema de autenticación ASP.NET personalizado; reemplaza
    /// la validación del JWT solo dentro de los tests.
    /// </summary>
    private sealed class UsuarioPruebaHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public UsuarioPruebaHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder) { }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, Guid.Empty.ToString()),
                new Claim(ClaimTypes.Name, "[TEST] usuario"),
                new Claim(ClaimTypes.Email, "usuario@test.local"),
            };
            var identidad = new ClaimsIdentity(claims, TestAuthScheme);
            var ticket = new AuthenticationTicket(
                new ClaimsPrincipal(identidad), TestAuthScheme);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
