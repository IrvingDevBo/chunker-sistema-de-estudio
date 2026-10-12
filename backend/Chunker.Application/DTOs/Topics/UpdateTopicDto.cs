namespace Chunker.Application.DTOs.Topics;

/// <summary>
/// Entrada para editar un tema. La dificultad 1–5 alimenta el "hard start"
/// (Fase 5.4); <see cref="TiempoEstimadoMin"/> alimenta las métricas
/// estimado-vs-real (Fase 8.4).
/// </summary>
public record UpdateTopicDto(string Nombre, int? Dificultad, int? TiempoEstimadoMin = null);
