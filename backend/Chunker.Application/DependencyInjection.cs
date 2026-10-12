using Chunker.Application.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Chunker.Application;

/// <summary>
/// CONCEPTO: Método de extensión de registro por capa.
/// Cada capa expone UN punto de entrada ("AddApplication") que registra sus
/// propios servicios en el contenedor de DI. Program.cs (composition root)
/// solo encadena AddApplication() + AddInfrastructure(): así la API no
/// conoce los detalles internos de cada capa y agregar un servicio nuevo
/// no toca Program.cs.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // "Scoped": una instancia por request HTTP — el ciclo de vida natural
        // para servicios que participan de una unidad de trabajo con la BD.
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ISubjectService, SubjectService>();
        services.AddScoped<ITopicService, TopicService>();
        services.AddScoped<INoteService, NoteService>();
        services.AddScoped<IPomodoroService, PomodoroService>();
        services.AddScoped<ICardService, CardService>();
        services.AddScoped<IVideoService, VideoService>();
        services.AddScoped<IImportService, ImportService>();
        services.AddScoped<IPlanService, PlanService>();
        services.AddScoped<IReminderService, ReminderService>();
        services.AddScoped<IStudyService, StudyService>();
        services.AddScoped<IRondaService, RondaService>();
        services.AddScoped<IPendienteService, PendienteService>();
        services.AddScoped<IMetricasService, MetricasService>();
        services.AddScoped<ISincronizadorCalendario, SincronizadorCalendario>();
        // Fase 10: el puente (solo lectura).
        services.AddScoped<IEvidenciaService, EvidenciaService>();
        services.AddScoped<IVelocidadRepasoService, VelocidadRepasoService>();
        services.AddScoped<ISugerenciaService, SugerenciaService>();

        // FluentValidation escanea este assembly y registra TODOS los
        // validadores (IValidator<T>) automáticamente: agregar un validador
        // nuevo no requiere tocar esta clase (Open/Closed de SOLID).
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        return services;
    }
}
