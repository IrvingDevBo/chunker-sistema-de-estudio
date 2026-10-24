using Chunker.Application.DTOs.Notes;
using FluentValidation;

namespace Chunker.Application.Validators;

public class CreateNoteValidator : AbstractValidator<CreateNoteDto>
{
    public CreateNoteValidator()
    {
        RuleFor(x => x.TopicId)
            .NotEmpty().WithMessage("La nota debe pertenecer a un tema.");

        // Título obligatorio y separado del cuerpo: requisito explícito del
        // PRD §5.3 (cada chunk necesita un nombre propio para ser una "pieza").
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("El título de la nota es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("El cuerpo de la nota es obligatorio (¡recuerda de memoria!).");

        RuleFor(x => x.Metaphor)
            .MaximumLength(500);

        RuleFor(x => x.Difficulty)
            .InclusiveBetween(1, 5)
            .When(x => x.Difficulty.HasValue)
            .WithMessage("La dificultad va de 1 a 5.");
    }
}

public class UpdateNoteValidator : AbstractValidator<UpdateNoteDto>
{
    public UpdateNoteValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("El título de la nota es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("El cuerpo de la nota es obligatorio.");

        RuleFor(x => x.Metaphor)
            .MaximumLength(500);

        RuleFor(x => x.Difficulty)
            .InclusiveBetween(1, 5)
            .When(x => x.Difficulty.HasValue)
            .WithMessage("La dificultad va de 1 a 5.");

        // Recurso (A2a): texto largo (un fragmento de transcripción), pero acotado para que una
        // pegada accidental de algo enorme no llegue a la base. Tope amplio a propósito.
        RuleFor(x => x.Resource)
            .MaximumLength(100_000)
            .WithMessage("El Recurso no puede pasar de 100 000 caracteres.");
    }
}
