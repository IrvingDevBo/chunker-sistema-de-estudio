namespace Chunker.Application.DTOs.Subjects;

/// <summary>
/// DTO de salida de una materia (lo que ve el frontend).
/// Fase 8.1: <paramref name="Type"/> ("Estudio" | "Trabajo") decide el
/// vocabulario de la UI (Materia/Tema vs. Proyecto/Tarea) y el flujo del ciclo.
///
/// Datos por materia para el hub (change datos-por-materia-y-mezcla-de-repaso, D1):
/// <paramref name="ReviewsDue"/> repasos vencidos, <paramref name="NextReview"/> el
/// próximo repaso (el más cercano), <paramref name="LastActivity"/> la última vez que
/// se empezó a estudiar la materia y <paramref name="ReviewUrgency"/> la urgencia
/// colapsada por materia ("vencido" | "aTiempo" | "opcional", valor de SuggestionUrgency.Name()).
/// <paramref name="LastTopicId"/>/<paramref name="LastTopicName"/> son el último tema estudiado
/// (el del pomodoro de LastActivity), para el cierre guiado del hub (change ui-hub-jerarquia-y-cierre-guiado);
/// null si la materia nunca tuvo un pomodoro.
/// Viajan en este mismo DTO (no en un endpoint paralelo) para que el hub haga una sola llamada.
/// </summary>
public record SubjectDto(
    Guid Id,
    string Name,
    string? Description,
    string? Color,
    DateTime CreatedAt,
    string Type,
    int ReviewsDue,
    DateTime? NextReview,
    DateTime? LastActivity,
    string ReviewUrgency,
    Guid? LastTopicId = null,
    string? LastTopicName = null,
    // Puente al vault (change add-vault-export): URL del curso de la materia. Va al final y opcional
    // para no romper a quien construye el DTO sin ella. Null = la materia no tiene URL de curso.
    string? CourseUrl = null);
