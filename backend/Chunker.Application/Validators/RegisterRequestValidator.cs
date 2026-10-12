using Chunker.Application.DTOs.Auth;
using FluentValidation;

namespace Chunker.Application.Validators;

/// <summary>
/// CONCEPTO: Validación con FluentValidation.
/// Cada DTO de entrada tiene un validador que declara sus reglas con una
/// API fluida (encadenada). ¿Por qué no DataAnnotations ([Required] etc.)?
/// Porque FluentValidation separa las reglas del DTO (Single Responsibility),
/// permite reglas complejas/condicionales y mensajes personalizados, y se
/// registra por DI escaneando el assembly (ver DependencyInjection.cs).
/// Los servicios ejecutan ValidateAndThrowAsync; si falla, la
/// ValidationException llega al middleware que responde HTTP 400 con la
/// lista de errores por campo.
/// </summary>
public class RegisterRequestValidator : AbstractValidator<RegisterRequestDto>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El email es obligatorio.")
            .EmailAddress().WithMessage("El email no tiene un formato válido.")
            .MaximumLength(200);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres.")
            .MaximumLength(100);

        RuleFor(x => x.Nombre)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(100);
    }
}
