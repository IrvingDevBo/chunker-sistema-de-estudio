using Chunker.Application.DTOs.Reminders;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Validators;

/// <summary>Reglas comunes de hora "HH:mm" y tipo válido.</summary>
public static class ReminderReglas
{
    public static bool HoraValida(string hora) => TimeOnly.TryParse(hora, out _);

    public static bool TipoValido(string tipo) =>
        Enum.TryParse<TipoRecordatorio>(tipo, ignoreCase: false, out _);
}

public class CreateReminderValidator : AbstractValidator<CreateReminderDto>
{
    public CreateReminderValidator()
    {
        RuleFor(x => x.Tipo)
            .Must(ReminderReglas.TipoValido)
            .WithMessage("Tipo inválido: usa RepasoNocturno o SesionDiaria.");

        RuleFor(x => x.Hora)
            .Must(ReminderReglas.HoraValida)
            .WithMessage("La hora debe tener formato HH:mm (ej. 21:30).");
    }
}

public class UpdateReminderValidator : AbstractValidator<UpdateReminderDto>
{
    public UpdateReminderValidator()
    {
        RuleFor(x => x.Hora)
            .Must(ReminderReglas.HoraValida)
            .WithMessage("La hora debe tener formato HH:mm (ej. 21:30).");
    }
}
