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
        // Mezclas guardadas (datos-por-materia-y-mezcla-de-repaso, 4.3). El validador se registra solo
        // vía AddValidatorsFromAssembly de abajo.
        services.AddScoped<IReviewMixService, ReviewMixService>();
        services.AddScoped<ITopicService, TopicService>();
        services.AddScoped<INoteService, NoteService>();
        services.AddScoped<IPomodoroService, PomodoroService>();
        services.AddScoped<ICardService, CardService>();
        services.AddScoped<IVideoService, VideoService>();
        services.AddScoped<IImportService, ImportService>();
        // Importador "Actualizar preguntas" (spec card-update-import): crea y actualiza tarjetas por
        // marcador desde el texto de la revisión con la IA, con vista previa y guardado todo-o-nada.
        services.AddScoped<ICardUpdateImportService, CardUpdateImportService>();
        // "Revisar con IA" (spec ai-tutor-review): arma el texto de tutor para una nota o una selección.
        services.AddScoped<ITutorReviewService, TutorReviewService>();
        // Carga en bloque de un curso (carga-en-bloque-de-curso): vía separada del
        // round-trip que crea la jerarquía materia→tema→nota→tarjeta de un .md.
        services.AddScoped<ICourseImportService, CourseImportService>();
        services.AddScoped<IPlanService, PlanService>();
        services.AddScoped<IReminderService, ReminderService>();
        services.AddScoped<IStudyService, StudyService>();
        services.AddScoped<IRoundService, RoundService>();
        services.AddScoped<IActionItemService, ActionItemService>();
        services.AddScoped<IMetricsService, MetricsService>();
        services.AddScoped<ICalendarSynchronizer, CalendarSynchronizer>();
        // Fase 1 del puente al vault: compuerta + hash + idempotencia del envío.
        services.AddScoped<IVaultExportService, VaultExportService>();
        // Fase 10: el puente (solo lectura).
        services.AddScoped<IEvidenceService, EvidenceService>();
        services.AddScoped<IReviewSpeedService, ReviewSpeedService>();
        services.AddScoped<ISuggestionService, SuggestionService>();

        // FluentValidation escanea este assembly y registra TODOS los
        // validadores (IValidator<T>) automáticamente: agregar un validador
        // nuevo no requiere tocar esta clase (Open/Closed de SOLID).
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        return services;
    }
}
