namespace Chunker.Application.DTOs.Reminders;

/// <summary>
/// Recordatorio. Tipo e Hora como STRING en el contrato para que el frontend
/// no dependa de la numeración del enum: Tipo ∈ {"RepasoNocturno","SesionDiaria"},
/// Hora en formato "HH:mm".
/// </summary>
public record ReminderDto(Guid Id, string Type, string Time, bool IsActive);

public record CreateReminderDto(string Type, string Time, bool IsActive);

public record UpdateReminderDto(string Time, bool IsActive);
