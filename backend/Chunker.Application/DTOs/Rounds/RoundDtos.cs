namespace Chunker.Application.DTOs.Rounds;

/// <summary>
/// Crear una ronda de práctica (Fase 6.2 / 6.5).
/// - <paramref name="TopicIds"/>: 1 tema (PorTema) o 2–3 (Intercalada).
/// - <paramref name="Turbo"/>: si true, modo Turbo (todas las tarjetas, ignora SM-2).
/// - <paramref name="Size"/>: 10 o 15 (por defecto 15). Se ignora en Turbo.
/// El Modo NO lo manda el cliente: lo deriva el servicio (turbo → Turbo; si no,
/// 1 tema → PorTema, 2–3 → Intercalada).
///
/// A1a/A2g (spec practice-card-selection): con <paramref name="CardIds"/> el modo es Selection
/// (EXACTAMENTE esas tarjetas, barajadas, aprobadas o no); los temas se derivan de las tarjetas, así
/// que <paramref name="TopicIds"/> puede ir vacío.
/// </summary>
public record CreateRoundDto(List<Guid> TopicIds, bool Turbo = false, int Size = 15, List<Guid>? CardIds = null, List<Guid>? ExcludeCardIds = null);

/// <summary>
/// Guardar mi respuesta a una tarjeta de la ronda. Resultado opcional ("Saque"/"Falle").
/// Fase 11.2: los tres últimos permiten marcar que la TARJETA está mal (no yo).
/// Son opcionales y por defecto false/null: una respuesta sin marcas se guarda
/// exactamente igual que antes de la Fase 11.
/// </summary>
public record SaveAnswerDto(
    Guid CardId,
    string MyAnswer,
    string? Result,
    bool QuestionFlagged = false,
    bool MetaphorFlagged = false,
    string? Remark = null);

/// <summary>
/// Una tarjeta dentro de una ronda + mi respuesta (si ya la contesté).
/// Pregunta/Respuesta oficial vienen de la tarjeta viva; si la tarjeta fue
/// borrada (CardId null), llegan como marcador.
/// </summary>
public record RoundItemDto(
    Guid AnswerId,
    int Order,
    Guid? CardId,
    string Question,
    string Answer,
    string TopicName,
    string SubjectName,
    string? SubjectColor,
    string? MyAnswer,
    string? Result,
    // Fase 7.5: se revela junto con la respuesta oficial, colapsada.
    string? Metaphor = null,
    // Fase 11.2: marcas de problema hechas durante la ronda.
    bool QuestionFlagged = false,
    bool MetaphorFlagged = false,
    string? Remark = null,
    // Fase 11.4: los 8 hex del Card.Id — identifican la tarjeta sin ambigüedad
    // en la evaluación externa. Null si la tarjeta fue borrada.
    string? Marker = null);

/// <summary>
/// Detalle completo de una ronda: cabecera + todas sus tarjetas en orden (con
/// mis respuestas). Sirve para practicar, retomar y ver el detalle histórico.
/// </summary>
public record RoundDetailDto(
    Guid Id,
    DateOnly Date,
    string Mode,
    DateTime CreatedAt,
    DateTime? ClosedAt,
    List<string> Topics,
    List<RoundItemDto> Items,
    // Cierre guiado: ids de los temas ancla de la ronda (derivado de RoundTopic, sin columna
    // nueva). Permite que "Calificá en repaso" acote /repaso a esos temas. Opcional y al final
    // para no romper a quien construye el DTO a mano.
    List<Guid>? TopicIds = null);

/// <summary>Fila del historial de rondas (lista de /rondas).</summary>
public record RoundSummaryDto(
    Guid Id,
    DateOnly Date,
    string Mode,
    DateTime? ClosedAt,
    List<string> Topics,
    int Total,
    int Answered);

/// <summary>Markdown de la ronda para pegar a Claude (Fase 6.3).</summary>
public record RoundMarkdownDto(string File, string Content);
