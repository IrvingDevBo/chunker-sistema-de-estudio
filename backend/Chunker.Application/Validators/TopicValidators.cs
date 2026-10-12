using Chunker.Application.DTOs.Topics;
using FluentValidation;

namespace Chunker.Application.Validators;

/// <summary>
/// Los validadores de crear/editar tema comparten reglas, así que se agrupan
/// en un archivo. InclusiveBetween valida el rango de dificultad 1–5 solo
/// cuando viene informada (es opcional).
/// </summary>
public class CreateTopicValidator : AbstractValidator<CreateTopicDto>
{
    public CreateTopicValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre del tema es obligatorio.")
            .MaximumLength(100);

        RuleFor(x => x.Dificultad)
            .InclusiveBetween(1, 5)
            .When(x => x.Dificultad.HasValue)
            .WithMessage("La dificultad va de 1 a 5.");

        // Fase 8.4: estimación opcional; 6000 min = 100 h, techo sano.
        RuleFor(x => x.TiempoEstimadoMin)
            .InclusiveBetween(1, 6000)
            .When(x => x.TiempoEstimadoMin.HasValue)
            .WithMessage("La estimación va de 1 a 6000 minutos.");

    }
}

public class UpdateTopicValidator : AbstractValidator<UpdateTopicDto>
{
    public UpdateTopicValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre del tema es obligatorio.")
            .MaximumLength(100);

        RuleFor(x => x.Dificultad)
            .InclusiveBetween(1, 5)
            .When(x => x.Dificultad.HasValue)
            .WithMessage("La dificultad va de 1 a 5.");

        // Fase 8.4: estimación opcional; 6000 min = 100 h, techo sano.
        RuleFor(x => x.TiempoEstimadoMin)
            .InclusiveBetween(1, 6000)
            .When(x => x.TiempoEstimadoMin.HasValue)
            .WithMessage("La estimación va de 1 a 6000 minutos.");

    }
}
