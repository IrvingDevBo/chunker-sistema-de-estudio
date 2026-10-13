using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.Reminders;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using FluentValidation;

namespace Chunker.Application.Services;

/// <summary>
/// CRUD de recordatorios. En esta sub-fase (5.2) el DISPARO vive en el
/// frontend (Notification API con la app abierta). En 5.6c un BackgroundService
/// leerá esta misma tabla para disparar sin navegador — por eso el estado
/// (hora, activo) vive en la BD y no en el cliente.
/// </summary>
public class ReminderService : IReminderService
{
    private readonly IRepository<Reminder> _reminders;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateReminderDto> _createValidator;
    private readonly IValidator<UpdateReminderDto> _updateValidator;

    public ReminderService(
        IRepository<Reminder> reminders,
        IUnitOfWork unitOfWork,
        IValidator<CreateReminderDto> createValidator,
        IValidator<UpdateReminderDto> updateValidator)
    {
        _reminders = reminders;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<List<ReminderDto>> GetAllAsync(CancellationToken ct = default)
    {
        var all = await _reminders.GetAllAsync(ct);
        return all.OrderBy(r => r.Time).Select(ToDto).ToList();
    }

    public async Task<ReminderDto> CreateAsync(CreateReminderDto dto, CancellationToken ct = default)
    {
        await _createValidator.ValidateAndThrowAsync(dto, ct);

        var tipo = EnumPersistence.ParseReminderType(dto.Type);

        // A lo sumo uno por tipo: si ya existe, se edita con PUT (el índice
        // único lo garantiza también a nivel BD).
        var existentes = await _reminders.GetAllAsync(ct);
        if (existentes.Any(r => r.Type == tipo))
            throw new ConflictException($"Ya existe un recordatorio de tipo {tipo}. Edítalo en vez de crear otro.");

        var reminder = new Reminder
        {
            Id = Guid.NewGuid(),
            Type = tipo,
            Time = TimeOnly.Parse(dto.Time),
            IsActive = dto.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        await _reminders.AddAsync(reminder, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return ToDto(reminder);
    }

    public async Task<ReminderDto> UpdateAsync(Guid id, UpdateReminderDto dto, CancellationToken ct = default)
    {
        await _updateValidator.ValidateAndThrowAsync(dto, ct);

        var reminder = await _reminders.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Recordatorio", id);

        reminder.Time = TimeOnly.Parse(dto.Time);
        reminder.IsActive = dto.IsActive;
        _reminders.Update(reminder);
        await _unitOfWork.SaveChangesAsync(ct);

        return ToDto(reminder);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var reminder = await _reminders.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Recordatorio", id);

        _reminders.Remove(reminder);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    // "HH:mm" (sin segundos) en el contrato: es lo que la UI muestra y edita.
    private static ReminderDto ToDto(Reminder r) =>
        new(r.Id, r.Type.ToDb(), r.Time.ToString("HH:mm"), r.IsActive);
}
