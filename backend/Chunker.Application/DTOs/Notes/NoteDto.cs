namespace Chunker.Application.DTOs.Notes;

/// <summary>
/// DTO de salida de una nota/chunk. Desde la Fase 2 incluye sus tags y
/// enlaces salientes (el chunking completo: la pieza + cómo encaja).
/// </summary>
public record NoteDto(
    Guid Id,
    Guid TopicId,
    string Title,
    string Body,
    string? Metaphor,
    int? Difficulty,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    List<string> Tags,
    List<NoteLinkDto> Links,
    int Cards,
    List<Videos.VideoRefDto> Videos);
