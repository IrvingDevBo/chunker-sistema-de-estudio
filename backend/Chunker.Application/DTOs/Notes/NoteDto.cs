namespace Chunker.Application.DTOs.Notes;

/// <summary>
/// DTO de salida de una nota/chunk. Desde la Fase 2 incluye sus tags y
/// enlaces salientes (el chunking completo: la pieza + cómo encaja).
/// </summary>
public record NoteDto(
    Guid Id,
    Guid TopicId,
    string Titulo,
    string Cuerpo,
    string? Metafora,
    int? Dificultad,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    List<string> Tags,
    List<NoteLinkDto> Enlaces,
    int Tarjetas,
    List<Videos.VideoRefDto> Videos);
