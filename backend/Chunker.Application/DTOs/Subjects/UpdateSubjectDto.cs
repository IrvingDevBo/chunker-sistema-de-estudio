namespace Chunker.Application.DTOs.Subjects;

/// <summary>
/// DTO de entrada para editar una materia existente.
/// Fase 8.1: se puede cambiar el <paramref name="Type"/> (Estudio ↔ Trabajo).
/// Es solo presentación + flujo: las sesiones históricas NO se reinterpretan.
/// Si no viene, el tipo actual se conserva.
/// </summary>
public record UpdateSubjectDto(string Name, string? Description, string? Color, string? Type = null);
