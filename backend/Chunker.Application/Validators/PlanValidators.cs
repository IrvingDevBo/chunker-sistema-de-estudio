using Chunker.Application.DTOs.Plans;
using FluentValidation;

namespace Chunker.Application.Validators;

/// <summary>
/// El límite de 1–3 ítems NO es un capricho de UI: la memoria de trabajo
/// sostiene ~4 elementos (ficha 3 del curso). Un plan corto es realista y
/// evita el sobre-plan que reintroduce el "dolor del producto" (ficha 14).
/// Por eso se valida también en el backend, no solo en el formulario.
/// </summary>
public class CreatePlanValidator : AbstractValidator<CreatePlanDto>
{
    public CreatePlanValidator()
    {
        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Elige al menos 1 tema para mañana.")
            .Must(items => items.Count <= 3)
            .WithMessage("Máximo 3 temas: menos es más para tu memoria de trabajo.");

        RuleForEach(x => x.Items).SetValidator(new PlanItemValidator());
    }
}

public class UpdatePlanValidator : AbstractValidator<UpdatePlanDto>
{
    public UpdatePlanValidator()
    {
        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("El plan debe tener al menos 1 tema.")
            .Must(items => items.Count <= 3)
            .WithMessage("Máximo 3 temas: menos es más para tu memoria de trabajo.");

        RuleForEach(x => x.Items).SetValidator(new PlanItemValidator());
    }
}

/// <summary>Validador reutilizable de cada ítem (compuesto por los de arriba).</summary>
public class PlanItemValidator : AbstractValidator<CreatePlanItemDto>
{
    public PlanItemValidator()
    {
        RuleFor(x => x.Texto)
            .NotEmpty().WithMessage("Cada tema del plan necesita una descripción.")
            .MaximumLength(200);

        // Coherencia del ancla: no se puede fijar un tema sin su materia.
        RuleFor(x => x.SubjectId)
            .NotNull()
            .When(x => x.TopicId.HasValue)
            .WithMessage("Si anclas un tema, indica también su materia.");
    }
}
