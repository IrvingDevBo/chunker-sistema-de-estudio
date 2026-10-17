namespace Chunker.Application.DTOs.Topics;

/// <summary>DTO de salida de un tema (nivel intermedio del chunking).</summary>
public record TopicDto(
    Guid Id,
    Guid SubjectId,
    string Name,
    int? Difficulty,
    DateTime CreatedAt,
    // Fase 8.4: estimación en minutos (opcional). El tiempo REAL no se guarda
    // aquí: se deriva sumando el foco de las sesiones completadas del tema.
    int? EstimatedTimeMin,
    // change separar-practica-y-repaso-espaciado: cuántas tarjetas del tema están
    // EN PRÁCTICA (sin aprobar). Hace visible que hay material esperando aprobación.
    // Opcional al final para no romper a quien construye el DTO a mano.
    int CardsInPractice = 0);
