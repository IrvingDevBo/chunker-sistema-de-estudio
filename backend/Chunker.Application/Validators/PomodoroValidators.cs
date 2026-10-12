using Chunker.Application.DTOs.Pomodoros;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Validators;

public class StartPomodoroValidator : AbstractValidator<StartPomodoroDto>
{
    /// <summary>¿La sesión es de cronómetro? (Fase 7.1: ahí no hay duración planeada).</summary>
    private static bool EsCronometro(StartPomodoroDto x) =>
        string.Equals(x.Modo, nameof(ModoSesion.Cronometro), StringComparison.OrdinalIgnoreCase);

    public StartPomodoroValidator()
    {
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.TopicId).NotEmpty();

        // Fase 7.1: el modo es opcional; si viene, debe ser un valor del enum.
        RuleFor(x => x.Modo)
            .Must(m => Enum.TryParse<ModoSesion>(m, ignoreCase: true, out _))
            .When(x => x.Modo is not null)
            .WithMessage("Modo inválido: usa 'Temporizador' o 'Cronometro'.");

        // Rango 1–120: configurable (PRD §5.2) pero dentro de lo razonable.
        // El mínimo de 1 min además permite probar el ciclo completo rápido.
        RuleFor(x => x.FaseFocoMin).InclusiveBetween(1, 120)
            .When(x => !EsCronometro(x))
            .WithMessage("La fase de foco va de 1 a 120 minutos.");
        RuleFor(x => x.FaseNotasMin).InclusiveBetween(1, 120)
            .When(x => !EsCronometro(x))
            .WithMessage("La fase de notas va de 1 a 120 minutos.");
        RuleFor(x => x.FaseSinPantallaMin).InclusiveBetween(1, 120)
            .When(x => !EsCronometro(x))
            .WithMessage("La fase sin pantalla va de 1 a 120 minutos.");

        // En CRONÓMETRO no hay duración planeada: se acepta 0 (el tiempo real se
        // mide y se manda al completar; el descanso se calcula con Flowtime).
        RuleFor(x => x.FaseFocoMin).InclusiveBetween(0, 120).When(EsCronometro);
        RuleFor(x => x.FaseNotasMin).InclusiveBetween(0, 120).When(EsCronometro);
        RuleFor(x => x.FaseSinPantallaMin).InclusiveBetween(0, 120).When(EsCronometro);
    }
}

/// <summary>
/// Fase 12.1: hasta ahora el cierre no se validaba en absoluto — `Bitacora` tenía
/// un HasMaxLength(2000) que SQLite NO aplica, así que en la práctica no había
/// tope. Con la bitácora de Estudio el campo pasa a recibir texto pegado, y un
/// límite explícito deja de ser opcional.
/// </summary>
public class CompletePomodoroValidator : AbstractValidator<CompletePomodoroDto>
{
    public CompletePomodoroValidator()
    {
        RuleFor(x => x.Bitacora)
            .MaximumLength(8000)
            .WithMessage("La bitácora no puede pasar de 8000 caracteres.");
    }
}

public class CreateDistractionValidator : AbstractValidator<CreateDistractionDto>
{
    public CreateDistractionValidator()
    {
        RuleFor(x => x.Texto)
            .NotEmpty().WithMessage("Escribe el pensamiento para sacarlo de la cabeza.")
            .MaximumLength(300);
    }
}
