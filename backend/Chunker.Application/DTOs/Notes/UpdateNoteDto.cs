namespace Chunker.Application.DTOs.Notes;

/// <summary>Entrada para editar una nota existente.</summary>
public record UpdateNoteDto(
    string Title,
    string Body,
    string? Metaphor,
    int? Difficulty,
    // Puente al vault (change add-vault-export): null = no tocar la marca de referencia (la edición de
    // contenido del frontend no la manda y no debe borrarla); true/false = fijarla.
    bool? IsReference = null,
    // Recurso (A2a): null = no tocar el Recurso (la edición de contenido no lo manda y no debe
    // borrarlo); texto = fijarlo; vacío o solo espacios = quitarlo. Mismo criterio que IsReference.
    string? Resource = null);
