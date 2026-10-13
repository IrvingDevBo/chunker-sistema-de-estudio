using Chunker.Application.DTOs.Reminders;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Validators;

/// <summary>Reglas comunes de hora "HH:mm" y tipo válido.</summary>
public static class ReminderRules
{
    public static bool ValidTime(string hora) => TimeOnly.TryParse(hora, out _);

    public static bool TipoValido(string tipo) =>
        EnumPersistence.TryParseReminderType(tipo, false, out _);
}

public class CreateReminderValidator : AbstractValidator<CreateReminderDto>
{
    public CreateReminderValidator()
    {
        RuleFor(x => x.Type)
            .Must(ReminderRules.TipoValido)
            .WithMessage("Tipo inválido: usa RepasoNocturno o SesionDiaria.");

        RuleFor(x => x.Time)
            .Must(ReminderRules.ValidTime)
            .WithMessage("La hora debe tener formato HH:mm (ej. 21:30).");
    }
}

public class UpdateReminderValidator : AbstractValidator<UpdateReminderDto>
{
    public UpdateReminderValidator()
    {
        RuleFor(x => x.Time)
            .Must(ReminderRules.ValidTime)
            .WithMessage("La hora debe tener formato HH:mm (ej. 21:30).");
    }
}
