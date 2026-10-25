using Chunker.Application.DTOs.Topics;

namespace Chunker.Application.Services;

/// <summary>Casos de uso de temas (nivel intermedio del chunking).</summary>
public interface ITopicService
{
    Task<List<TopicDto>> GetBySubjectAsync(Guid subjectId, CancellationToken ct = default);
    Task<TopicDto> CreateAsync(Guid subjectId, CreateTopicDto dto, CancellationToken ct = default);
    Task<TopicDto> UpdateAsync(Guid id, UpdateTopicDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);

    /// <summary>Aprobar un tema: sus tarjetas en práctica pasan a aprobadas (entran al repaso espaciado).</summary>
    Task ApproveAsync(Guid id, CancellationToken ct = default);

    /// <summary>Devolver un tema a la práctica: sus tarjetas vuelven a práctica sin perder agenda ni historial.</summary>
    Task ReturnToPracticeAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Devuelve el id del tema "Conexiones y escenarios" de la materia, creándolo si no existe (A2f,
    /// spec connection-questions). Lo reconoce por la marca interna, no por el nombre; nunca crea dos.
    /// </summary>
    Task<Guid> GetOrCreateConnectionsTopicAsync(Guid subjectId, CancellationToken ct = default);
}
