using System.Text;
using Chunker.Api.Middleware;
using Chunker.Api.Notifications;
using Chunker.Application;
using Chunker.Application.Services;
using Chunker.Infrastructure;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

// =============================================================================
// CONCEPTO: COMPOSITION ROOT (Program.cs).
// Este es el ÚNICO lugar donde todas las capas se conocen y se ensamblan:
// aquí se registran los servicios en el contenedor de DI y se arma el
// pipeline HTTP. Domain/Application/Infrastructure nunca se referencian
// "hacia afuera"; la API, como capa más externa, compone el sistema.
// =============================================================================

// CONCEPTO (Fase 5.6): ContentRoot explícito = carpeta del ejecutable.
// Por defecto ASP.NET lee appsettings*.json desde el DIRECTORIO DE TRABAJO,
// que como Servicio de Windows es C:\Windows\System32 (no la carpeta del exe):
// sin esto, el servicio no encontraría appsettings.json y fallaría al arrancar
// con "Falta la sección 'Jwt'". Fijar el ContentRoot a AppContext.BaseDirectory
// (donde viven el exe y sus appsettings*.json) lo resuelve en CUALQUIER modo:
// consola, servicio, o ejecutado desde cualquier carpeta. En desarrollo el SDK
// copia appsettings*.json al bin, así que también funciona ahí.
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = AppContext.BaseDirectory
});

// CONCEPTO (Fase 5.6b): hosting como SERVICIO DE WINDOWS.
// UseWindowsService() hace que la app se integre con el Administrador de
// servicios (SCM) cuando se ejecuta como servicio: arranca al encender la PC
// y sigue viva sin terminal. Es un NO-OP cuando se corre como consola normal
// (desarrollo), así que es seguro dejarlo siempre.
builder.Host.UseWindowsService();

// --- 1) Registro de servicios (contenedor de DI) ---

builder.Services.AddControllers();

// Health check nativo (Fase 5.6d): permite saber si el servidor está vivo.
builder.Services.AddHealthChecks();

// Recordatorios server-side (Fase 5.6c): dispara los avisos sin navegador.
builder.Services.AddHostedService<ReminderBackgroundService>();

// Cada capa registra lo suyo (ver DependencyInjection.cs de cada proyecto).
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// CONCEPTO (Fase 9): ASP.NET Data Protection — el cifrado que YA trae el
// framework, usado para guardar el refresh token de Google en disco sin añadir
// ninguna librería de criptografía.
//
// Dos ajustes deliberados:
// 1) Las claves se guardan en C:\chunker\keys (junto a la base), no en el
//    perfil del usuario: si vivieran en el perfil, el token cifrado por el
//    navegador con TU cuenta no lo podría descifrar el Servicio de Windows,
//    que corre como LocalSystem.
// 2) En Windows, esas claves se protegen a su vez con DPAPI a nivel de MÁQUINA
//    (protectToLocalMachine: true), por el mismo motivo: que cualquier cuenta
//    de esta máquina pueda leerlas, pero solo de esta máquina.
var carpetaDatos = builder.Configuration["Google:DatosPath"] ?? @"C:\chunker";
var carpetaClaves = Path.Combine(carpetaDatos, "keys");
Directory.CreateDirectory(carpetaClaves);
var dataProtection = builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(carpetaClaves))
    .SetApplicationName("Chunker");
if (OperatingSystem.IsWindows())
    dataProtection.ProtectKeysWithDpapi(protectToLocalMachine: true);

// CORS: el frontend (Vite, puerto 5173) es OTRO origen que el API (5225);
// sin esta política el navegador bloquea las llamadas fetch/axios.
const string CorsFrontend = "frontend";
builder.Services.AddCors(options =>
    options.AddPolicy(CorsFrontend, policy => policy
        .WithOrigins("http://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()));

// CONCEPTO: Autenticación JWT Bearer.
// Configura CÓMO se valida cada token entrante: firma (misma clave simétrica
// con la que se emitió), emisor, audiencia y expiración. Si algo no cuadra,
// la request llega a [Authorize] sin identidad → 401.
var jwt = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
    ?? throw new InvalidOperationException("Falta la sección 'Jwt' en appsettings.json");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            // Sin margen extra: el token expira exactamente cuando dice.
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// Swagger (Swashbuckle) con soporte JWT: define el esquema "Bearer" para que
// la UI muestre el botón "Authorize" y adjunte el token a cada request de prueba.
// Nota de versión: Swashbuckle 10 usa Microsoft.OpenApi 2.x, donde los tipos
// viven en el namespace raíz (ya no existe Microsoft.OpenApi.Models) y la
// referencia al esquema se expresa con OpenApiSecuritySchemeReference.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Chunker API",
        Version = "v1",
        Description = "Sistema de estudio basado en Learning How to Learn — Fase 0 (fundaciones + auth)."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Pega aquí el token JWT (sin el prefijo 'Bearer '): se obtiene en /api/auth/login.",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    // En Swashbuckle 10 el requisito se declara con una función que recibe el
    // documento OpenAPI (para poder referenciar el esquema "Bearer" definido arriba).
    options.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
    {
        { new OpenApiSecuritySchemeReference("Bearer", doc), new List<string>() }
    });
});

var app = builder.Build();

// CONCEPTO: fail-fast que aísla la base de PRUEBA de la REAL.
// En verificaciones automáticas (entorno "Testing") la configuración podría,
// por error, seguir apuntando a C:\chunker (la base real) o a chunker.db (la
// de desarrollo); si eso pasara, Migrate() de más abajo escribiría sobre
// datos de Irving. TestingDatabaseGuard es una función PURA (Application) que
// detecta ese caso ANTES de tocar el disco; aquí solo se la invoca con el
// entorno real (app.Environment, recién disponible después de Build()) y se
// aborta el arranque, con el mismo estilo fail-fast que la sección 'Jwt'.
if (TestingDatabaseGuard.IsProtectedDatabase(
        builder.Configuration.GetConnectionString("Default"), app.Environment.EnvironmentName))
{
    throw new InvalidOperationException(
        "El entorno 'Testing' no puede apuntar a la base real (C:\\chunker) ni a la de " +
        "desarrollo (chunker.db). Configurá una cadena de conexión dedicada a pruebas " +
        "(p. ej. 'Data Source=chunker-test.db') antes de verificar.");
}

// --- 2) Migraciones automáticas al arrancar ---
// CONCEPTO: EF Core Code First. Al iniciar, la app aplica las migraciones
// pendientes: la primera vez CREA chunker.db con todo el esquema. Así el
// proyecto corre sin ningún paso manual de base de datos.
//
// ⚠️ RUTA ABSOLUTA COMO SERVICIO (Fase 5.6): un Servicio de Windows NO corre
// con el directorio de trabajo de la terminal, así que una ruta relativa
// ("Data Source=chunker.db") crearía una BD vacía en otra carpeta. En ese modo
// se configura una ruta ABSOLUTA (p. ej. C:\chunker\chunker.db) en
// appsettings. Aquí se asegura que el DIRECTORIO exista (SQLite crea el
// archivo, pero no la carpeta) para evitar un fallo al migrar.
AsegurarDirectorioSqlite(builder.Configuration.GetConnectionString("Default"));

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
    db.Database.Migrate();
}

static void AsegurarDirectorioSqlite(string? connectionString)
{
    if (string.IsNullOrWhiteSpace(connectionString)) return;
    // Extraer "Data Source=..." de la cadena de conexión.
    var parte = connectionString.Split(';')
        .FirstOrDefault(p => p.TrimStart().StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase));
    var ruta = parte?.Split('=', 2)[1].Trim();
    if (string.IsNullOrWhiteSpace(ruta) || !Path.IsPathRooted(ruta)) return; // relativa: sin acción
    var dir = Path.GetDirectoryName(ruta);
    if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
        Directory.CreateDirectory(dir);
}

// --- 3) Pipeline HTTP (el ORDEN importa) ---

// Primero el manejo de excepciones: envuelve TODO lo que sigue.
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(); // UI en /swagger
}

app.UseCors(CorsFrontend);

// CONCEPTO (Fase 5.6a): el backend SIRVE el frontend compilado.
// En el modo "siempre encendido" no hay Vite: el build de React vive en
// wwwroot y lo sirve el propio backend, de modo que http://localhost:5225
// entrega API + web desde un solo proceso/puerto (decisión D-31).
// UseDefaultFiles mapea "/" → index.html; UseStaticFiles sirve wwwroot.
// En desarrollo wwwroot está vacío (se usa Vite en :5173), así que esto no
// estorba. El MapFallbackToFile va al FINAL (ver abajo).
app.UseDefaultFiles();
app.UseStaticFiles();

// Autenticación ANTES que autorización: primero se establece QUIÉN es
// (leer/validar el JWT), luego se decide SI PUEDE ([Authorize]).
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Estado del servidor (Fase 5.6d): anónimo, para poder consultarlo sin login
// (el frontend lo pinta como indicador verde/rojo).
app.MapHealthChecks("/health").AllowAnonymous();

// Apagado controlado (Fase 5.6d): SOLO autenticado. Detiene el proceso; para
// reencender hay que usar `sc start ChunkerApi` (el navegador no puede
// levantar un proceso inexistente — se avisa en la UI).
app.MapPost("/admin/shutdown", (IHostApplicationLifetime vida) =>
{
    vida.StopApplication();
    return Results.Ok(new { mensaje = "Apagando servidor…" });
}).RequireAuthorization();

// CONCEPTO: SPA fallback para react-router. Cualquier ruta que NO sea de la
// API, Swagger o un archivo estático, devuelve index.html para que el
// enrutado del lado cliente (react-router) tome el control. Va al FINAL: solo
// captura lo que nadie más atendió.
app.MapFallbackToFile("index.html");

app.Run();

// CONCEPTO (infra de tests de integración): WebApplicationFactory<Program> necesita
// que la clase de entrada sea visible desde el proyecto de tests. Como Program.cs usa
// top-level statements, la clase Program es implícita e interna; esta declaración parcial
// pública la expone SIN cambiar ningún comportamiento de la aplicación.
public partial class Program { }
