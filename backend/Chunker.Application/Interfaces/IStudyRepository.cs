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
    Task<Dictionary<Guid, List<string>>> GetRecentCalificacionesAsync(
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
    Task<List<CardContexto>> GetCardContextsAsync(CancellationToken ct = default);

    /// <summary>
    /// Fase 11.1: notas SIN tarjetas creadas dentro del rango UTC dado, solo de
    /// materias de tipo Estudio. El rango lo calcula el servicio a partir del
    /// día LOCAL (mismo criterio que el puente de la Fase 10).
    /// </summary>
    Task<List<NotaSinTarjetas>> GetNotasSinTarjetasAsync(
        DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default);

    /// <summary>
    /// Fase 11.3: marcas de problema hechas en rondas, con el contexto de su
    /// tarjeta y el <c>UpdatedAt</c> de esta. Devuelve TODAS las marcas: decidir
    /// cuáles siguen abiertas es política y vive en el servicio.
    /// </summary>
    Task<List<MarcaDeProblema>> GetMarcasDeProblemaAsync(CancellationToken ct = default);
}

/// <summary>Proyección de una nota huérfana de tarjetas (Fase 11.1).</summary>
public record NotaSinTarjetas(
    Guid Id, string Titulo, Guid TopicId, string TopicNombre,
    Guid SubjectId, string SubjectNombre, DateTime CreatedAt);

/// <summary>
/// Una marca de problema con lo necesario para decidir si sigue abierta
/// (Fase 11.3). <c>CardUpdatedAt</c> es null si la tarjeta nunca se editó.
/// </summary>
public record MarcaDeProblema(
    Guid CardId, string Pregunta, Guid NoteId, Guid TopicId, string TopicNombre,
    Guid SubjectId, string SubjectNombre, DateTime? CardUpdatedAt,
    bool PreguntaConProblema, bool MetaforaConProblema, string? Observacion,
    DateTime MarcadaEn);

/// <summary>Proyección ligera de una tarjeta con su ubicación en la jerarquía (Fase 6.4).</summary>
public record CardContexto(Guid CardId, string Pregunta, Guid TopicId, string TopicNombre, string SubjectNombre);
