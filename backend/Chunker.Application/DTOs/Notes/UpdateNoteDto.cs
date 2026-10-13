namespace Chunker.Application.DTOs.Notes;

/// <summary>Entrada para editar una nota existente.</summary>
public record UpdateNoteDto(
    string Title,
    string Body,
    string? Metaphor,
    int? Difficulty);
