using Chunker.Application.DTOs.Subjects;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Validators;

public class CreateSubjectValidator : AbstractValidator<CreateSubjectDto>
{
    public CreateSubjectValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre de la materia es obligatorio.")
            .MaximumLength(100);

        RuleFor(x => x.Description)
            .MaximumLength(500);

        // Regla condicional: el color solo se valida si viene informado.
        // Formato hex tipo "#7c3aed" (lo usa la UI como color de acento).
        RuleFor(x => x.Color)
            .Matches("^#[0-9a-fA-F]{6}$")
            .When(x => !string.IsNullOrWhiteSpace(x.Color))
            .WithMessage("El color debe ser hexadecimal, ej. #7c3aed.");

        // Fase 8.1: tipo opcional; si viene, debe ser un valor del enum.
        RuleFor(x => x.Type)
            .Must(t => EnumPersistence.TryParseSubjectType(t, true, out _))
            .When(x => x.Type is not null)
            .WithMessage("Tipo inválido: usa 'Estudio' o 'Trabajo'.");
    }
}
