namespace Chunker.Application.DTOs.Subjects;

/// <summary>
/// DTO de salida de una materia (lo que ve el frontend).
/// Fase 8.1: <paramref name="Type"/> ("Estudio" | "Trabajo") decide el
/// vocabulario de la UI (Materia/Tema vs. Proyecto/Tarea) y el flujo del ciclo.
/// </summary>
public record SubjectDto(
    Guid Id,
    string Name,
    string? Description,
    string? Color,
    DateTime CreatedAt,
    string Type);
