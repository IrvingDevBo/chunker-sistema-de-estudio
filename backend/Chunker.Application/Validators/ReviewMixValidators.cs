using Chunker.Application.DTOs.ReviewMixes;
using FluentValidation;

namespace Chunker.Application.Validators;

/// <summary>
/// Reglas de entrada de una mezcla. Las que dependen de la BD (que las materias existan) NO van acá:
/// el validador no tiene repositorios, así que lo verifica el servicio antes de guardar.
/// </summary>
public class CreateReviewMixValidator : AbstractValidator<CreateReviewMixDto>
{
    public CreateReviewMixValidator()
    {
        // NotEmpty en string también rechaza espacios en blanco: "   " no es un nombre.
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre de la mezcla es obligatorio.")
            .MaximumLength(100);

        // CONCEPTO: regla de dominio para evitar un caso peligroso. Una mezcla SIN materias, usada como
        // filtro, se confundiría con "sin filtro" (null/vacío = todas las materias, design D4). Por eso
        // una mezcla debe elegir al menos una materia.
        RuleFor(x => x.SubjectIds)
            .NotEmpty().WithMessage("Una mezcla necesita al menos una materia.");
    }
}
