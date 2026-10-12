using Chunker.Application.DTOs.Notes;
using FluentValidation;

namespace Chunker.Application.Validators;

public class SetTagsValidator : AbstractValidator<SetTagsDto>
{
    public SetTagsValidator()
    {
        RuleFor(x => x.Tags)
            .NotNull()
            .Must(t => t.Count <= 20).WithMessage("Máximo 20 tags por nota.");

        // RuleForEach: valida CADA elemento de la colección con sus reglas.
        RuleForEach(x => x.Tags)
            .NotEmpty().WithMessage("Los tags no pueden estar vacíos.")
            .MaximumLength(50).WithMessage("Cada tag admite hasta 50 caracteres.");
    }
}

public class CreateLinkValidator : AbstractValidator<CreateLinkDto>
{
    public CreateLinkValidator()
    {
        RuleFor(x => x.ToNoteId)
            .NotEmpty().WithMessage("Indica la nota destino del enlace.");
    }
}
