using Chunker.Application.DTOs.Rounds;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Validators;

/// <summary>
/// Crear ronda (Fase 6.2/6.5): 1–3 temas. El tope de tamaño (10/15) es
/// deliberado: una ronda debe caber en un Pomodoro con respuestas abiertas de
/// 1–3 min; la evidencia favorece sesiones pequeñas y espaciadas. En Turbo el
/// tamaño se ignora (trae todo el alcance).
/// </summary>
public class CreateRoundValidator : AbstractValidator<CreateRoundDto>
{
    public CreateRoundValidator()
    {
        // Modo Selection (CardIds): los temas se derivan de las tarjetas, así que TopicIds va vacío.
        // En ese caso se exige al menos una tarjeta; si no, al menos un tema (1–3).
        RuleFor(x => x.CardIds)
            .NotEmpty().WithMessage("Elige al menos una tarjeta.")
            .When(x => x.TopicIds.Count == 0);

        RuleFor(x => x.TopicIds)
            .NotEmpty().WithMessage("Elige al menos 1 tema.")
            .When(x => x.CardIds is null || x.CardIds.Count == 0);

        RuleFor(x => x.TopicIds)
            .Must(t => t.Count <= 3)
            .WithMessage("Máximo 3 temas por ronda.");

        // Solo 10 o 15 (salvo Turbo, donde el tamaño no aplica).
        RuleFor(x => x.Size)
            .Must(t => t is 10 or 15)
            .When(x => !x.Turbo)
            .WithMessage("El tamaño de la ronda debe ser 10 o 15.");
    }
}

/// <summary>Guardar respuesta: mi texto es obligatorio; el auto-marcado es opcional pero, si viene, válido.</summary>
public class SaveAnswerValidator : AbstractValidator<SaveAnswerDto>
{
    public SaveAnswerValidator()
    {
        RuleFor(x => x.CardId).NotEmpty();

        RuleFor(x => x.MyAnswer)
            .NotEmpty().WithMessage("Escribe tu respuesta antes de revelar.")
            .MaximumLength(8000);

        // Auto-marcado opcional: si viene, debe ser un valor del enum.
        RuleFor(x => x.Result)
            .Must(r => EnumPersistence.TryParseRoundResult(r, false, out _))
            .When(x => x.Result is not null)
            .WithMessage("Resultado inválido: usa 'Saque' o 'Falle'.");

        // Fase 11.2: la observación es una anotación al vuelo, no un informe.
        RuleFor(x => x.Remark)
            .MaximumLength(500)
            .WithMessage("La observación no puede pasar de 500 caracteres.");
    }
}
