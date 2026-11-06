namespace Chunker.Application.DTOs.Cards;

/// <summary>
/// Tarjeta con su estado de repaso (para la Biblioteca).
/// <paramref name="ApprovedAt"/> (change separar-practica-y-repaso-espaciado):
/// nulo = EN PRÁCTICA (no entra al repaso espaciado); con fecha = APROBADA. La UI
/// la usa para mostrar el próximo repaso solo en las aprobadas e indicar las que
/// están en práctica. Opcional al final para no romper a quien construye el DTO a mano.
/// </summary>
public record CardDto(
    Guid Id,
    Guid NoteId,
    string Question,
    string Answer,
    string Marker,
    int Interval,
    double EaseFactor,
    int Repetitions,
    DateTime NextReview,
    string? LastResult,
    string? Metaphor = null,
    DateTime? ApprovedAt = null,
    // A2e (spec ai-tutor-review): la marca "revisar". ReviewRequested es la señal DERIVADA (abierta)
    // que usa la UI; ReviewRequestedAt es la fecha cruda. Opcionales al final para no romper a quien
    // construye el DTO a mano.
    bool ReviewRequested = false,
    DateTime? ReviewRequestedAt = null,
    // D1 (flujos-diarios-completos): solo los llena POST /cards/{id}/review. El frontend los devuelve al
    // deshacer la calificación. Opcionales al final para no romper a quien construye el DTO a mano.
    Guid? ReviewLogId = null,
    ScheduleSnapshotDto? PreviousSchedule = null);

/// <summary>Copia de los 5 campos de la agenda SM-2 de una tarjeta (para deshacer una calificación).</summary>
public record ScheduleSnapshotDto(int Interval, double EaseFactor, int Repetitions, DateTime NextReview, string? LastResult);

/// <summary>Cuerpo de <c>POST /api/cards/{id}/review/undo</c>: el log a borrar y la agenda previa a restaurar.</summary>
public record UndoReviewDto(Guid ReviewLogId, ScheduleSnapshotDto Previous);

public record CreateCardDto(string Question, string Answer, string? Metaphor = null);

/// <summary>Cuerpo de <c>PUT /api/cards/{id}/review-request</c>: pone (true) o quita (false) la marca "revisar".</summary>
public record ReviewRequestFlagDto(bool Requested);

/// <summary>
/// Estado de una tarjeta para ELEGIRLA en una práctica (spec practice-card-selection, 7.2): su pregunta
/// y sus estados, SIN la respuesta (elegir no es repasar). <paramref name="FailsSinceEdit"/> cuenta los
/// "fallé" desde su última edición.
/// </summary>
public record PracticeCardStateDto(
    Guid CardId,
    string Question,
    bool Approved,
    int FailsSinceEdit,
    bool ReviewRequested,
    bool Reported,
    // D5 (flujos-diarios-completos): nivel del mapa (CardLevel como texto) y los datos que lo explican. Opcionales
    // al final para no romper a quien construye el DTO a mano. Nunca incluye la respuesta.
    string? Level = null,
    int HitsSinceEdit = 0,
    int DistinctHitDays = 0,
    DateTime? LastHitAt = null,
    DateTime? NextReview = null);

public record UpdateCardDto(string Question, string Answer, string? Metaphor = null);

/// <summary>
/// Tarjeta en la COLA de repaso: además del Q/A lleva contexto (materia,
/// tema, nota) para que al repasar sepas de qué chunk viene la pieza.
///
/// Fase 5.4: <c>IlusionCompetencia</c> es una SEÑAL CALCULADA (no persistida):
/// true cuando la tarjeta lleva varias calificaciones seguidas "fácil" sin
/// ningún fallo — posible ilusión de competencia (ficha 6), o pregunta
/// demasiado sencilla. La UI lo usa para una sugerencia suave.
/// </summary>
public record DueCardDto(
    Guid CardId,
    string Question,
    string Answer,
    string NoteTitle,
    string TopicName,
    string SubjectName,
    string? SubjectColor,
    bool CompetenceIllusion = false,
    // Fase 7.5: la metáfora se muestra SOLO tras revelar la respuesta, y colapsada
    // (verla antes sería una pista gratis que arruina el recuerdo activo).
    string? Metaphor = null,
    // polish-ui-and-ux (D4): parámetros OPCIONALES al final para que StudyService
    // (intercalar) siga construyendo el DTO sin cambios.
    // QUÉ: IsNew marca la tarjeta con pocas repeticiones; IntervalPreview trae los
    // días que tendría el próximo repaso con cada calificación (solo si es nueva).
    // POR QUÉ: ver el intervalo en las primeras repeticiones ayuda a calibrar la
    // autoevaluación (LHTL); en las maduras sería ruido.
    bool IsNew = false,
    IntervalPreviewDto? IntervalPreview = null);

/// <summary>Días hasta el próximo repaso según cada calificación (calculados con SM-2 real).</summary>
public record IntervalPreviewDto(int Again, int Hard, int Good, int Easy);

/// <summary>Autoevaluación: "otraVez" | "dificil" | "bien" | "facil".</summary>
public record ReviewRequestDto(string Grade);

// ------------------------------- Fase 6.1 -------------------------------

/// <summary>
/// Una tarjeta dentro de un lote pegado ("banco de preguntas"). Fase 7.5:
/// <paramref name="Metaphor"/> es el TERCER segmento opcional del formato
/// pegado (pregunta --- respuesta --- metáfora ===).
/// </summary>
public record CardBatchItemDto(string Question, string Answer, string? Metaphor = null);

/// <summary>
/// Carga masiva de tarjetas (Fase 6.1). Crea UNA nota contenedora en el tema
/// (con <paramref name="NoteTitle"/> o un título por defecto) y cuelga de ella
/// todas las tarjetas. El parseo del texto pegado ocurre en el frontend; aquí
/// llega ya estructurado.
/// </summary>
public record CreateCardBatchDto(string? NoteTitle, List<CardBatchItemDto> Cards);

/// <summary>Resultado del lote: la nota contenedora creada y cuántas tarjetas entraron.</summary>
public record CardBatchResultDto(Guid NoteId, string NoteTitle, int Created);

/// <summary>
/// D7 (flujos-diarios-completos): cuándo vence el próximo repaso (<paramref name="Date"/>, instante UTC de la
/// tarjeta aprobada más próxima) y cuántas tarjetas aprobadas vencen ESE mismo día local (<paramref name="Count"/>).
/// </summary>
public record NextReviewDto(DateTime Date, int Count);
