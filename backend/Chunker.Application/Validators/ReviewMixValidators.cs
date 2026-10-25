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

        // A1b (spec scoped-review): una mezcla es de MATERIAS XOR de TEMAS. Exactamente una de las dos
        // listas debe traer ids. Ni vacía (se confundiría con "sin filtro", design D4) ni ambas a la vez.
        RuleFor(x => x)
            .Must(x =>
            {
                var tieneMaterias = x.SubjectIds is { Count: > 0 };
                var tieneTemas = x.TopicIds is { Count: > 0 };
                return tieneMaterias ^ tieneTemas; // XOR: una u otra, no ambas, no ninguna
            })
            .WithMessage("Una mezcla debe tener materias O temas, no ambos ni ninguno.");
    }
}
