using Chunker.Application.DTOs.ActionItems;
using FluentValidation;

namespace Chunker.Application.Validators;

/// <summary>
/// Un pendiente es una nota corta ("falta el índice en esa tabla"), no una
/// descripción larga: el límite de 300 empuja a escribirlo en una línea,
/// que es lo que lo hace útil al releerlo en la apertura del siguiente bloque.
/// </summary>
public class CreateActionItemValidator : AbstractValidator<CreateActionItemDto>
{
    public CreateActionItemValidator()
    {
        RuleFor(x => x.Text)
            .NotEmpty().WithMessage("Escribe el pendiente.")
            .MaximumLength(300);
    }
}
