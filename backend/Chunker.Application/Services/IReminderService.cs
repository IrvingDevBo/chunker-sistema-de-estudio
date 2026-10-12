using Chunker.Application.DTOs.Reminders;

namespace Chunker.Application.Services;

/// <summary>Casos de uso de recordatorios (PRD Fase 5.2): la "señal" del hábito.</summary>
public interface IReminderService
{
    Task<List<ReminderDto>> GetAllAsync(CancellationToken ct = default);
    Task<ReminderDto> CreateAsync(CreateReminderDto dto, CancellationToken ct = default);
    Task<ReminderDto> UpdateAsync(Guid id, UpdateReminderDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
