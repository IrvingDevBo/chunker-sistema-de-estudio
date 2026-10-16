namespace Chunker.Application.DTOs.Subjects;

/// <summary>
/// Agregados de UNA materia para el hub (change datos-por-materia-y-mezcla-de-repaso).
/// Lo produce <c>ISubjectRepository</c> con GROUP BY en SQL; el mapeo al
/// <see cref="SubjectDto"/> y la urgencia se componen después en SubjectService.
/// </summary>
/// <param name="SubjectId">Materia a la que corresponden los agregados.</param>
/// <param name="ReviewsDue">Tarjetas de la materia con repaso vencido (NextReview &lt;= ahora).</param>
/// <param name="NextReview">Menor NextReview entre sus tarjetas; null si no tiene tarjetas agendadas.</param>
/// <param name="LastActivity">Máximo StartedAt de sus pomodoros (incluye los sin CompletedAt); null si nunca tuvo uno.</param>
/// <param name="LastTopicId">Tema del MISMO pomodoro que fija LastActivity (el de StartedAt máximo); null si no hay pomodoros.
/// Opcional al final para no romper a quien construye el agregado sin este dato.</param>
/// <param name="LastTopicName">Nombre de ese tema; null si no hay pomodoros.</param>
public record SubjectAggregate(
    Guid SubjectId,
    int ReviewsDue,
    DateTime? NextReview,
    DateTime? LastActivity,
    Guid? LastTopicId = null,
    string? LastTopicName = null);
