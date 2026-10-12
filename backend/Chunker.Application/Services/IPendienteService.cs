using Chunker.Application.DTOs.Pendientes;

namespace Chunker.Application.Services;

/// <summary>Casos de uso de los pendientes de una tarea/tema (Fase 8.3).</summary>
public interface IPendienteService
{
    /// <summary>Pendientes del tema; <paramref name="soloAbiertos"/> filtra los ya resueltos.</summary>
    Task<List<PendienteDto>> GetByTopicAsync(Guid topicId, bool soloAbiertos, CancellationToken ct = default);

    Task<PendienteDto> CreateAsync(Guid topicId, CreatePendienteDto dto, CancellationToken ct = default);

    /// <summary>Marcar resuelto es una ACCIÓN de negocio (idempotente), no un PUT libre.</summary>
    Task<PendienteDto> ResolverAsync(Guid id, CancellationToken ct = default);

    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
