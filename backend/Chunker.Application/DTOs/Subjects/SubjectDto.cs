namespace Chunker.Application.DTOs.Subjects;

/// <summary>
/// DTO de salida de una materia (lo que ve el frontend).
/// Fase 8.1: <paramref name="Tipo"/> ("Estudio" | "Trabajo") decide el
/// vocabulario de la UI (Materia/Tema vs. Proyecto/Tarea) y el flujo del ciclo.
/// </summary>
public record SubjectDto(
    Guid Id,
    string Nombre,
    string? Descripcion,
    string? Color,
    DateTime CreatedAt,
    string Tipo);
