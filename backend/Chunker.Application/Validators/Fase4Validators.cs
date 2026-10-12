using Chunker.Application.DTOs.Import;
using Chunker.Application.DTOs.Videos;
using FluentValidation;

namespace Chunker.Application.Validators;

public class CreateVideoValidator : AbstractValidator<CreateVideoDto>
{
    public CreateVideoValidator()
    {
        RuleFor(x => x.Url)
            .NotEmpty().WithMessage("La URL es obligatoria.")
            .MaximumLength(500)
            .Must(u => Uri.TryCreate(u, UriKind.Absolute, out var uri)
                       && (uri.Scheme == "http" || uri.Scheme == "https"))
            .WithMessage("La URL debe ser http(s) válida.");

        RuleFor(x => x.Titulo)
            .NotEmpty().WithMessage("El título es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Plataforma).MaximumLength(50);
    }
}

public class UpdateVideoValidator : AbstractValidator<UpdateVideoDto>
{
    public UpdateVideoValidator()
    {
        RuleFor(x => x.Url)
            .NotEmpty().WithMessage("La URL es obligatoria.")
            .MaximumLength(500)
            .Must(u => Uri.TryCreate(u, UriKind.Absolute, out var uri)
                       && (uri.Scheme == "http" || uri.Scheme == "https"))
            .WithMessage("La URL debe ser http(s) válida.");

        RuleFor(x => x.Titulo)
            .NotEmpty().WithMessage("El título es obligatorio.")
            .MaximumLength(200);

        RuleFor(x => x.Plataforma).MaximumLength(50);
    }
}

public class ImportRequestValidator : AbstractValidator<ImportRequestDto>
{
    public ImportRequestValidator()
    {
        RuleFor(x => x.Archivos)
            .NotEmpty().WithMessage("Incluye al menos un archivo .md.")
            .Must(a => a.Count <= 100).WithMessage("Máximo 100 archivos por importación.");

        RuleForEach(x => x.Archivos).ChildRules(archivo =>
        {
            archivo.RuleFor(a => a.Nombre).NotEmpty().MaximumLength(300);
            archivo.RuleFor(a => a.Contenido).NotEmpty().WithMessage("El archivo está vacío.");
        });
    }
}
