using Chunker.Application.DTOs.Topics;

namespace Chunker.Application.Services;

/// <summary>Casos de uso de temas (nivel intermedio del chunking).</summary>
public interface ITopicService
{
    Task<List<TopicDto>> GetBySubjectAsync(Guid subjectId, CancellationToken ct = default);
    Task<TopicDto> CreateAsync(Guid subjectId, CreateTopicDto dto, CancellationToken ct = default);
    Task<TopicDto> UpdateAsync(Guid id, UpdateTopicDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
