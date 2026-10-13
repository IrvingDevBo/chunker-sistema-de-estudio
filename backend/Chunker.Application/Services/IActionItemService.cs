using Chunker.Application.DTOs.ActionItems;

namespace Chunker.Application.Services;

/// <summary>Casos de uso de los pendientes de una tarea/tema (Fase 8.3).</summary>
public interface IActionItemService
{
    /// <summary>Pendientes del tema; <paramref name="soloAbiertos"/> filtra los ya resueltos.</summary>
    Task<List<ActionItemDto>> GetByTopicAsync(Guid topicId, bool soloAbiertos, CancellationToken ct = default);

    Task<ActionItemDto> CreateAsync(Guid topicId, CreateActionItemDto dto, CancellationToken ct = default);

    /// <summary>Marcar resuelto es una ACCIÓN de negocio (idempotente), no un PUT libre.</summary>
    Task<ActionItemDto> ResolverAsync(Guid id, CancellationToken ct = default);

    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
