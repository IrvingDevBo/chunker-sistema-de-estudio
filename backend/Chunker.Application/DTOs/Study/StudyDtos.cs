namespace Chunker.Application.DTOs.Study;

/// <summary>
/// Tema candidato a "hard-start" (empezar por lo difícil, ficha 19). Ordenados
/// por Dificultad desc: el modo difuso trabaja lo duro en segundo plano.
/// </summary>
public record HardStartTopicDto(
    Guid TopicId,
    string TopicName,
    Guid SubjectId,
    string SubjectName,
    int? Difficulty,
    int Notes,
    // polish-ui-and-ux D14 (QUÉ): total de tarjetas del tema y cuántas siguen en práctica.
    // POR QUÉ: Practicar muestra "aprobado"/"N en práctica" y avisa si la ronda pedida
    // supera las tarjetas disponibles. Opcionales al final: no rompen a quien ya construía el DTO.
    int Cards = 0,
    int CardsInPractice = 0);

/// <summary>
/// Sesión intercalada (interleaving real, ficha 7): la lista de temas que se
/// están mezclando + las tarjetas ya ALTERNADAS entre ellos (round-robin).
/// </summary>
public record InterleavedSessionDto(
    List<string> Topics,
    List<Cards.DueCardDto> Cards);

// ------------------------------- Fase 6.4 -------------------------------

/// <summary>
/// Tema "dominado": cada tarjeta con ≥3 repasos y ≥90% de aciertos (bien/fácil).
/// Señal para pedirle a Claude un set más difícil (rotación de bancos).
/// </summary>
public record MasteredTopicDto(
    Guid TopicId,
    string TopicName,
    string SubjectName,
    int Cards,
    double HitRate);

/// <summary>Tarjeta "atascada": sus últimos 3 repasos fueron "otraVez/dificil". Reescríbela (Feynman).</summary>
public record StuckCardDto(
    Guid CardId,
    string Question,
    string TopicName,
    string SubjectName);

/// <summary>Las dos listas de la señal de rotación de bancos (Fase 6.4).</summary>
public record MasterySignalsDto(
    List<MasteredTopicDto> Mastered,
    List<StuckCardDto> Stuck);

// ------------------------------- Fase 11 -------------------------------

/// <summary>
/// Una nota que se escribió y nunca se convirtió en tarjetas (Fase 11.1).
/// Escribir la nota es elaboración; recuperarla después es lo que la fija. Sin
/// tarjeta, la nota es un archivo, no un recuerdo.
/// </summary>
public record NoteWithoutCardsDto(
    Guid Id,
    string Title,
    string SubjectName,
    string TopicName,
    Guid TopicId,
    Guid SubjectId,
    int DaysSinceCreation);

/// <summary>Total + la lista. El total permite decir "y N más" sin pintarlas todas.</summary>
public record NotesWithoutCardsDto(int Total, List<NoteWithoutCardsDto> Notes);

/// <summary>
/// Una tarjeta que marqué como problemática durante una ronda y que TODAVÍA no
/// he editado (Fase 11.3). Si la misma tarjeta se marcó en varias rondas se
/// agrega en una sola fila: los booleanos con OR y las observaciones apiladas.
/// </summary>
public record ReportedCardDto(
    Guid CardId,
    string Question,
    Guid NoteId,
    string TopicName,
    string SubjectName,
    Guid SubjectId,
    Guid TopicId,
    bool QuestionProblem,
    bool MetaphorProblem,
    List<string> Remarks,
    DateTime LastFlaggedAt,
    // A2h (spec ai-tutor-review): la tarjeta falló 3+ veces desde su última edición. Opcional al final
    // para no romper a quien construye el DTO a mano; motivo "falló 3 veces" en la UI.
    bool FailedThreeTimes = false,
    // D3 (flujos-diarios-completos): de dónde viene el reporte. Valores congelados en inglés, sin duplicados y
    // en este orden: "Round" (marca de problema en práctica), "ReviewFlag" (marca "revisar" abierta), "Fails"
    // (3+ fallas desde la edición). Opcional al final para no romper a quien construye el DTO a mano.
    List<string>? Origins = null);
