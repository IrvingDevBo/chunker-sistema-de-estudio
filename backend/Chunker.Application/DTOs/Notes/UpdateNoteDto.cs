namespace Chunker.Application.DTOs.Notes;

/// <summary>Entrada para editar una nota existente.</summary>
public record UpdateNoteDto(
    string Titulo,
    string Cuerpo,
    string? Metafora,
    int? Dificultad);
