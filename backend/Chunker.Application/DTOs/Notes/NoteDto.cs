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
    List<Videos.VideoRefDto> Videos,
    // Puente al vault (Fase 1): estado de exportación de la nota. Son opcionales a propósito: solo la
    // LISTA por tema los calcula (con una consulta en lote); en las demás respuestas van en null, que
    // significa "no calculado aquí", no "nunca exportada".
    string? VaultStatus = null,
    DateTime? VaultExportedAt = null,
    // Puente al vault (change add-vault-export): marca de material de referencia (source_kind reference).
    bool IsReference = false);
