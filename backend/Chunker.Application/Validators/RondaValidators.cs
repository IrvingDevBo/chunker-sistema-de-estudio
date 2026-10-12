using Chunker.Application.DTOs.Rondas;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Validators;

/// <summary>
/// Crear ronda (Fase 6.2/6.5): 1–3 temas. El tope de tamaño (10/15) es
/// deliberado: una ronda debe caber en un Pomodoro con respuestas abiertas de
/// 1–3 min; la evidencia favorece sesiones pequeñas y espaciadas. En Turbo el
/// tamaño se ignora (trae todo el alcance).
/// </summary>
public class CrearRondaValidator : AbstractValidator<CrearRondaDto>
{
    public CrearRondaValidator()
    {
        RuleFor(x => x.TemaIds)
            .NotEmpty().WithMessage("Elige al menos 1 tema.")
            .Must(t => t.Count <= 3)
            .WithMessage("Máximo 3 temas por ronda.");

        // Solo 10 o 15 (salvo Turbo, donde el tamaño no aplica).
        RuleFor(x => x.Tamano)
            .Must(t => t is 10 or 15)
            .When(x => !x.Turbo)
            .WithMessage("El tamaño de la ronda debe ser 10 o 15.");
    }
}

/// <summary>Guardar respuesta: mi texto es obligatorio; el auto-marcado es opcional pero, si viene, válido.</summary>
public class GuardarRespuestaValidator : AbstractValidator<GuardarRespuestaDto>
{
    public GuardarRespuestaValidator()
    {
        RuleFor(x => x.CardId).NotEmpty();

        RuleFor(x => x.MiRespuesta)
            .NotEmpty().WithMessage("Escribe tu respuesta antes de revelar.")
            .MaximumLength(8000);

        // Auto-marcado opcional: si viene, debe ser un valor del enum.
        RuleFor(x => x.Resultado)
            .Must(r => Enum.TryParse<ResultadoRonda>(r, out _))
            .When(x => x.Resultado is not null)
            .WithMessage("Resultado inválido: usa 'Saque' o 'Falle'.");

        // Fase 11.2: la observación es una anotación al vuelo, no un informe.
        RuleFor(x => x.Observacion)
            .MaximumLength(500)
            .WithMessage("La observación no puede pasar de 500 caracteres.");
    }
}
