using Chunker.Application.Interfaces;
using Chunker.Infrastructure.Google;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Chunker.Infrastructure.Security;
using Chunker.Infrastructure.Vault;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Chunker.Infrastructure;

/// <summary>
/// Registro de la capa Infrastructure en el contenedor de DI.
/// AQUÍ (y solo aquí) se decide qué implementación concreta satisface cada
/// interfaz de Application: EF Core+SQLite para repositorios, PBKDF2 para
/// hash, Microsoft.IdentityModel para JWT. Si mañana SQLite se cambia por
/// PostgreSQL, este archivo cambia y las capas internas ni se enteran.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        // SQLite: base de datos en un archivo local (chunker.db) — corre sin
        // instalar ningún servidor (requisito local-first del PRD §10).
        services.AddDbContext<ChunkerDbContext>(options =>
            options.UseSqlite(configuration.GetConnectionString("Default")));

        // El DbContext implementa IUnitOfWork: se registra un "alias" para que
        // quien pida IUnitOfWork reciba EL MISMO contexto scoped de la request
        // (no una segunda instancia con otro change tracker).
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<ChunkerDbContext>());

        // Registro GENÉRICO ABIERTO: resuelve IRepository<T> para cualquier T
        // con una sola línea (typeof con <> vacíos = tipo genérico abierto).
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<INoteRepository, NoteRepository>();
        services.AddScoped<ICardRepository, CardRepository>();
        services.AddScoped<IStatsRepository, StatsRepository>();
        services.AddScoped<IPlanRepository, PlanRepository>();
        services.AddScoped<IStudyRepository, StudyRepository>();
        services.AddScoped<IRoundRepository, RoundRepository>();
        services.AddScoped<IMetricsRepository, MetricsRepository>();
        services.AddScoped<IBridgeRepository, BridgeRepository>();
        services.AddScoped<IJournalRepository, JournalRepository>();
        services.AddScoped<ISubjectRepository, SubjectRepository>();
        // Repositorio específico de mezclas: la lectura con Include de sus materias (4.3).
        services.AddScoped<IReviewMixRepository, ReviewMixRepository>();
        // Repositorio específico de videos: la consulta "videos de una materia" (5.2).
        services.AddScoped<IVideoRepository, VideoRepository>();

        // --- Fase 9: puente con Google Calendar ---
        // Options con las credenciales (ausentes = integración 'no configurada',
        // nunca un fallo de arranque).
        services.Configure<GoogleSettings>(configuration.GetSection(GoogleSettings.SectionName));
        services.AddHttpClient();
        services.AddSingleton<GoogleStateStore>();
        services.AddScoped<GoogleConnection>();
        services.AddScoped<IGoogleConnection>(sp => sp.GetRequiredService<GoogleConnection>());
        services.AddScoped<ICalendarProvider, GoogleCalendarProvider>();

        // --- Fase 1 del puente al vault (Second Brain) ---
        // Solo la ruta de la carpeta de entrada; ausente = exportación "no disponible".
        services.Configure<VaultSettings>(configuration.GetSection(VaultSettings.SectionName));
        services.AddScoped<IVaultWriter, FileSystemVaultWriter>();
        // Filas de rastreo de los envíos (idempotencia y estado por nota).
        services.AddScoped<IVaultExportRepository, VaultExportRepository>();

        // Patrón Options: enlaza la sección "Jwt" de appsettings.json a la
        // clase tipada JwtSettings.
        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));

        // Singleton: el hasher y el generador de tokens no guardan estado por
        // request, una única instancia sirve para toda la app.
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        return services;
    }
}
