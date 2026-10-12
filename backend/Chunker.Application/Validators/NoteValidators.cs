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
        RuleFor(x => x.Titulo)
            .NotEmpty().WithMessage("El título de la nota es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Cuerpo)
            .NotEmpty().WithMessage("El cuerpo de la nota es obligatorio (¡recuerda de memoria!).");

        RuleFor(x => x.Metafora)
            .MaximumLength(500);

        RuleFor(x => x.Dificultad)
            .InclusiveBetween(1, 5)
            .When(x => x.Dificultad.HasValue)
            .WithMessage("La dificultad va de 1 a 5.");
    }
}

public class UpdateNoteValidator : AbstractValidator<UpdateNoteDto>
{
    public UpdateNoteValidator()
    {
        RuleFor(x => x.Titulo)
            .NotEmpty().WithMessage("El título de la nota es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Cuerpo)
            .NotEmpty().WithMessage("El cuerpo de la nota es obligatorio.");

        RuleFor(x => x.Metafora)
            .MaximumLength(500);

        RuleFor(x => x.Dificultad)
            .InclusiveBetween(1, 5)
            .When(x => x.Dificultad.HasValue)
            .WithMessage("La dificultad va de 1 a 5.");
    }
}
