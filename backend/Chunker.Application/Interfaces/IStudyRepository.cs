using Chunker.Application.DTOs.Study;
using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Consultas de la "práctica inteligente" (Fase 5.4). Todas se apoyan en datos
/// que YA se acumulan (`ReviewLog`) o campos que YA existen (`Topic.Dificultad`):
/// no hay modelo nuevo, es agregación/selección. Por eso viven en su propio
/// contrato (no encajan en IRepository&lt;T&gt;: devuelven estadísticas, no entidades).
/// </summary>
public interface IStudyRepository
{
    /// <summary>Por tarjeta: (fallos = otraVez|dificil, total de repasos) desde ReviewLog.</summary>
    Task<Dictionary<Guid, (int Fallos, int Total)>> GetFailureStatsAsync(CancellationToken ct = default);

    /// <summary>
    /// Por tarjeta (de las indicadas): sus calificaciones más recientes primero.
    /// Sirve para detectar la "ilusión de competencia" (racha de fácil sin fallo).
    /// </summary>
    Task<Dictionary<Guid, List<string>>> GetRecentGradesAsync(
        List<Guid> cardIds, CancellationToken ct = default);

    /// <summary>Temas ordenados por Dificultad desc (nulls al final), con nº de notas.</summary>
    Task<List<HardStartTopicDto>> GetTopicsByDifficultyAsync(CancellationToken ct = default);

    /// <summary>Tarjetas de los temas dados, con contexto (nota→tema→materia).</summary>
    Task<List<Card>> ListCardsByTopicsAsync(List<Guid> topicIds, CancellationToken ct = default);

    /// <summary>
    /// Fase 6.2: tarjetas de los temas dados CON su agenda SM-2 (Schedule) y
    /// contexto. Se necesita el Schedule para ordenar "vencidas primero".
    /// </summary>
    Task<List<Card>> ListCardsByTopicsWithScheduleAsync(List<Guid> topicIds, CancellationToken ct = default);

    /// <summary>Fase 6.4: contexto mínimo de TODAS las tarjetas (para la señal de dominio).</summary>
    Task<List<CardContext>> GetCardContextsAsync(CancellationToken ct = default);

    /// <summary>
    /// Fase 11.1: notas SIN tarjetas creadas dentro del rango UTC dado, solo de
    /// materias de tipo Estudio. El rango lo calcula el servicio a partir del
    /// día LOCAL (mismo criterio que el puente de la Fase 10).
    /// </summary>
    Task<List<NoteWithoutCards>> GetNotesWithoutCardsAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default);

    /// <summary>
    /// Fase 11.3: marcas de problema hechas en rondas, con el contexto de su
    /// tarjeta y el <c>UpdatedAt</c> de esta. Devuelve TODAS las marcas: decidir
    /// cuáles siguen abiertas es política y vive en el servicio.
    /// </summary>
    Task<List<ProblemFlag>> GetProblemFlagsAsync(CancellationToken ct = default);

    /// <summary>
    /// Autoreporte (A2h, spec ai-tutor-review): tarjetas con <paramref name="threshold"/> o más
    /// resultados "fallé" en rondas contados DESDE SU ÚLTIMA EDICIÓN (o su creación si nunca se editó).
    ///
    /// Qué fecha de la respuesta se usa (design D6, pregunta abierta resuelta en el apply):
    /// <c>RoundAnswer.CreatedAt</c>, que es el único timestamp por respuesta y coincide con la fecha de
    /// la ronda (las filas nacen al armarla, D-32). No hay un "respondida_en" aparte, así que esa es la
    /// "fecha de la ronda" que menciona el diseño.
    /// </summary>
    Task<List<CardFailCount>> GetCardsFailedSinceEditAsync(int threshold, CancellationToken ct = default);

    /// <summary>
    /// D3: tarjetas con la marca "revisar" ABIERTA (<c>ReviewRequestedAt</c> sin edición posterior). Misma
    /// proyección de contexto que <see cref="CardFailCount"/>, con la fecha de la marca.
    /// </summary>
    Task<List<ReviewRequestFlag>> GetOpenReviewRequestsAsync(CancellationToken ct = default);

    /// <summary>
    /// D5: aciertos de un conjunto de tarjetas desde su última edición (o su creación), en UN lote (sin N+1).
    /// Acierto = "fue bien" de ronda o "dificil" | "bien" | "facil" del repaso (D2). Devuelve fecha UTC por tarjeta.
    /// </summary>
    Task<Dictionary<Guid, List<DateTime>>> GetHitDatesSinceEditAsync(IReadOnlyCollection<Guid> cardIds, CancellationToken ct = default);
}

/// <summary>Tarjeta que acumuló fallas desde su última edición, con su contexto (A2h).</summary>
public record CardFailCount(
    Guid CardId, string Question, Guid NoteId, Guid TopicId, string TopicName,
    Guid SubjectId, string SubjectName, int MissedSinceEdit, DateTime LastFailAt);

/// <summary>Una tarjeta con la marca "revisar" abierta, con el contexto que muestra el panel de reportadas.</summary>
public record ReviewRequestFlag(
    Guid CardId, string Question, Guid NoteId, Guid TopicId, string TopicName,
    Guid SubjectId, string SubjectName, DateTime RequestedAt);

/// <summary>Proyección de una nota huérfana de tarjetas (Fase 11.1).</summary>
public record NoteWithoutCards(
    Guid Id, string Title, Guid TopicId, string TopicName,
    Guid SubjectId, string SubjectName, DateTime CreatedAt);

/// <summary>
/// Una marca de problema con lo necesario para decidir si sigue abierta
/// (Fase 11.3). <c>CardUpdatedAt</c> es null si la tarjeta nunca se editó.
/// </summary>
public record ProblemFlag(
    Guid CardId, string Question, Guid NoteId, Guid TopicId, string TopicName,
    Guid SubjectId, string SubjectName, DateTime? CardUpdatedAt,
    bool QuestionFlagged, bool MetaphorFlagged, string? Remark,
    DateTime FlaggedAt);

/// <summary>Proyección ligera de una tarjeta con su ubicación en la jerarquía (Fase 6.4).</summary>
public record CardContext(Guid CardId, string Question, Guid TopicId, string TopicName, string SubjectName);
