namespace Chunker.Application.DTOs.Notes;

/// <summary>El texto de "Revisar con IA" listo para copiar (spec ai-tutor-review).</summary>
public record TutorReviewDto(string Prompt);

/// <summary>Pedido de revisión sobre una selección de tarjetas (práctica, repaso o panel de reportadas).</summary>
public record TutorReviewRequestDto(List<Guid> CardIds);

/// <summary>
/// Pedido del prompt de conexión (A2f): con <paramref name="TopicIds"/> es conexión entre esos temas;
/// vacío o null es búsqueda profunda de la materia.
/// </summary>
public record ConnectionPromptRequestDto(List<Guid>? TopicIds = null);
