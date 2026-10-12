using Chunker.Application.DTOs.Subjects;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Validators;

public class UpdateSubjectValidator : AbstractValidator<UpdateSubjectDto>
{
    public UpdateSubjectValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre de la materia es obligatorio.")
            .MaximumLength(100);

        RuleFor(x => x.Descripcion)
            .MaximumLength(500);

        RuleFor(x => x.Color)
            .Matches("^#[0-9a-fA-F]{6}$")
            .When(x => !string.IsNullOrWhiteSpace(x.Color))
            .WithMessage("El color debe ser hexadecimal, ej. #7c3aed.");

        // Fase 8.1: tipo opcional; si viene, debe ser un valor del enum.
        RuleFor(x => x.Tipo)
            .Must(t => Enum.TryParse<TipoMateria>(t, ignoreCase: true, out _))
            .When(x => x.Tipo is not null)
            .WithMessage("Tipo inválido: usa 'Estudio' o 'Trabajo'.");
    }
}
