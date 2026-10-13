using Chunker.Application.DTOs.Cards;
using Chunker.Application.Services;
using FluentValidation;

namespace Chunker.Application.Validators;

public class CreateCardValidator : AbstractValidator<CreateCardDto>
{
    public CreateCardValidator()
    {
        RuleFor(x => x.Question)
            .NotEmpty().WithMessage("La pregunta es obligatoria.")
            .MaximumLength(500)
            // "::" es el separador del formato de flashcards de Obsidian:
            // si apareciera dentro de la pregunta rompería el parseo al
            // reimportar (la respuesta puede ir en varias líneas, la pregunta no).
            .Must(p => !p.Contains("::"))
            .WithMessage("La pregunta no puede contener '::' (es el separador del formato Obsidian).");

        RuleFor(x => x.Answer)
            .NotEmpty().WithMessage("La respuesta es obligatoria.")
            .MaximumLength(8000);

        // Fase 7.5: metáfora OPCIONAL. Límite 2000: es una analogía, no un ensayo.
        RuleFor(x => x.Metaphor)
            .MaximumLength(2000)
            .When(x => x.Metaphor is not null);

    }
}

public class UpdateCardValidator : AbstractValidator<UpdateCardDto>
{
    public UpdateCardValidator()
    {
        RuleFor(x => x.Question)
            .NotEmpty().WithMessage("La pregunta es obligatoria.")
            .MaximumLength(500)
            .Must(p => !p.Contains("::"))
            .WithMessage("La pregunta no puede contener '::' (es el separador del formato Obsidian).");

        RuleFor(x => x.Answer)
            .NotEmpty().WithMessage("La respuesta es obligatoria.")
            .MaximumLength(8000);

        // Fase 7.5: metáfora OPCIONAL. Límite 2000: es una analogía, no un ensayo.
        RuleFor(x => x.Metaphor)
            .MaximumLength(2000)
            .When(x => x.Metaphor is not null);

    }
}

public class ReviewRequestValidator : AbstractValidator<ReviewRequestDto>
{
    public ReviewRequestValidator()
    {
        RuleFor(x => x.Grade)
            .Must(c => Sm2Scheduler.Parse(c) is not null)
            .WithMessage("Calificación inválida: usa otraVez, dificil, bien o facil.");
    }
}

/// <summary>
/// Carga masiva (Fase 6.1): 1–100 tarjetas, cada una con las MISMAS reglas que
/// una tarjeta suelta (incluida la prohibición de "::" en la pregunta, D-25).
/// Así el lote no puede colar tarjetas que romperían el round-trip con Obsidian.
/// </summary>
public class CreateCardLoteValidator : AbstractValidator<CreateCardBatchDto>
{
    public CreateCardLoteValidator()
    {
        RuleFor(x => x.NoteTitle)
            .MaximumLength(200)
            .When(x => x.NoteTitle is not null);

        RuleFor(x => x.Cards)
            .NotEmpty().WithMessage("Pega al menos 1 tarjeta.")
            .Must(t => t.Count <= 100)
            .WithMessage("Máximo 100 tarjetas por lote.");

        RuleForEach(x => x.Cards).SetValidator(new CardLoteItemValidator());
    }
}

/// <summary>Cada ítem del lote reutiliza las reglas de una tarjeta.</summary>
public class CardLoteItemValidator : AbstractValidator<CardBatchItemDto>
{
    public CardLoteItemValidator()
    {
        RuleFor(x => x.Question)
            .NotEmpty().WithMessage("La pregunta es obligatoria.")
            .MaximumLength(500)
            .Must(p => !p.Contains("::"))
            .WithMessage("La pregunta no puede contener '::' (es el separador del formato Obsidian).");

        RuleFor(x => x.Answer)
            .NotEmpty().WithMessage("La respuesta es obligatoria.")
            .MaximumLength(8000);

        // Fase 7.5: metáfora OPCIONAL. Límite 2000: es una analogía, no un ensayo.
        RuleFor(x => x.Metaphor)
            .MaximumLength(2000)
            .When(x => x.Metaphor is not null);

    }
}
