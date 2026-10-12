using Chunker.Application.DTOs.Cards;
using Chunker.Application.Services;
using FluentValidation;

namespace Chunker.Application.Validators;

public class CreateCardValidator : AbstractValidator<CreateCardDto>
{
    public CreateCardValidator()
    {
        RuleFor(x => x.Pregunta)
            .NotEmpty().WithMessage("La pregunta es obligatoria.")
            .MaximumLength(500)
            // "::" es el separador del formato de flashcards de Obsidian:
            // si apareciera dentro de la pregunta rompería el parseo al
            // reimportar (la respuesta puede ir en varias líneas, la pregunta no).
            .Must(p => !p.Contains("::"))
            .WithMessage("La pregunta no puede contener '::' (es el separador del formato Obsidian).");

        RuleFor(x => x.Respuesta)
            .NotEmpty().WithMessage("La respuesta es obligatoria.")
            .MaximumLength(8000);

        // Fase 7.5: metáfora OPCIONAL. Límite 2000: es una analogía, no un ensayo.
        RuleFor(x => x.Metafora)
            .MaximumLength(2000)
            .When(x => x.Metafora is not null);

    }
}

public class UpdateCardValidator : AbstractValidator<UpdateCardDto>
{
    public UpdateCardValidator()
    {
        RuleFor(x => x.Pregunta)
            .NotEmpty().WithMessage("La pregunta es obligatoria.")
            .MaximumLength(500)
            .Must(p => !p.Contains("::"))
            .WithMessage("La pregunta no puede contener '::' (es el separador del formato Obsidian).");

        RuleFor(x => x.Respuesta)
            .NotEmpty().WithMessage("La respuesta es obligatoria.")
            .MaximumLength(8000);

        // Fase 7.5: metáfora OPCIONAL. Límite 2000: es una analogía, no un ensayo.
        RuleFor(x => x.Metafora)
            .MaximumLength(2000)
            .When(x => x.Metafora is not null);

    }
}

public class ReviewRequestValidator : AbstractValidator<ReviewRequestDto>
{
    public ReviewRequestValidator()
    {
        RuleFor(x => x.Calificacion)
            .Must(c => Sm2Scheduler.Parsear(c) is not null)
            .WithMessage("Calificación inválida: usa otraVez, dificil, bien o facil.");
    }
}

/// <summary>
/// Carga masiva (Fase 6.1): 1–100 tarjetas, cada una con las MISMAS reglas que
/// una tarjeta suelta (incluida la prohibición de "::" en la pregunta, D-25).
/// Así el lote no puede colar tarjetas que romperían el round-trip con Obsidian.
/// </summary>
public class CreateCardLoteValidator : AbstractValidator<CreateCardLoteDto>
{
    public CreateCardLoteValidator()
    {
        RuleFor(x => x.TituloNota)
            .MaximumLength(200)
            .When(x => x.TituloNota is not null);

        RuleFor(x => x.Tarjetas)
            .NotEmpty().WithMessage("Pega al menos 1 tarjeta.")
            .Must(t => t.Count <= 100)
            .WithMessage("Máximo 100 tarjetas por lote.");

        RuleForEach(x => x.Tarjetas).SetValidator(new CardLoteItemValidator());
    }
}

/// <summary>Cada ítem del lote reutiliza las reglas de una tarjeta.</summary>
public class CardLoteItemValidator : AbstractValidator<CardLoteItemDto>
{
    public CardLoteItemValidator()
    {
        RuleFor(x => x.Pregunta)
            .NotEmpty().WithMessage("La pregunta es obligatoria.")
            .MaximumLength(500)
            .Must(p => !p.Contains("::"))
            .WithMessage("La pregunta no puede contener '::' (es el separador del formato Obsidian).");

        RuleFor(x => x.Respuesta)
            .NotEmpty().WithMessage("La respuesta es obligatoria.")
            .MaximumLength(8000);

        // Fase 7.5: metáfora OPCIONAL. Límite 2000: es una analogía, no un ensayo.
        RuleFor(x => x.Metafora)
            .MaximumLength(2000)
            .When(x => x.Metafora is not null);

    }
}
