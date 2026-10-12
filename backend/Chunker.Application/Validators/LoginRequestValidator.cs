using Chunker.Application.DTOs.Auth;
using FluentValidation;

namespace Chunker.Application.Validators;

/// <summary>
/// Validación mínima del login: solo formato. La verificación real de las
/// credenciales es responsabilidad de AuthService (otra capa de la cebolla).
/// </summary>
public class LoginRequestValidator : AbstractValidator<LoginRequestDto>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El email es obligatorio.")
            .EmailAddress().WithMessage("El email no tiene un formato válido.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("La contraseña es obligatoria.");
    }
}
