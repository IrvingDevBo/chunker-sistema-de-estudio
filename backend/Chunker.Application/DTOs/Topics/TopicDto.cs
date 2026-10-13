namespace Chunker.Application.DTOs.Topics;

/// <summary>DTO de salida de un tema (nivel intermedio del chunking).</summary>
public record TopicDto(
    Guid Id,
    Guid SubjectId,
    string Name,
    int? Difficulty,
    DateTime CreatedAt,
    // Fase 8.4: estimación en minutos (opcional). El tiempo REAL no se guarda
    // aquí: se deriva sumando el foco de las sesiones completadas del tema.
    int? EstimatedTimeMin);
