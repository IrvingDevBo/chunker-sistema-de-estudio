using Chunker.Application.DTOs.Bridge;
using Chunker.Application.DTOs.Study;
using Chunker.Application.DTOs.Cards;
using Chunker.Application.Interfaces;
using Chunker.Application.Services;
using Chunker.Domain.Entities;

namespace Chunker.Tests.Fakes;

/// <summary>
/// FAKES en memoria para testear SuggestionService sin BD ni EF. Mismo criterio
/// que ImportFakes.cs: cada fake implementa TODOS los miembros de su interfaz;
/// los que la sugerencia de repaso no toca lanzan NotSupportedException, así un
/// cambio futuro que los use falla con mensaje claro en vez de devolver datos
/// falsos en silencio. Los que sí se usan reciben datos configurables por el test.
/// </summary>

/// <summary>Repositorio de tarjetas: reutiliza el genérico en memoria y devuelve
/// como "cola due" exactamente las tarjetas que el test sembró.</summary>
public class FakeCardRepositoryParaSugerencias : FakeRepository<Card>, ICardRepository
{
    public Task<List<DateTime>> ListFutureReviewDatesAsync(DateTime ahora, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<Card?> GetWithScheduleAsync(Guid id, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<Card>> ListByNoteAsync(Guid noteId, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<Card>> ListByTopicWithScheduleTrackedAsync(Guid topicId, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<Dictionary<Guid, int>> CountInPracticeByTopicAsync(IReadOnlyCollection<Guid> topicIds, CancellationToken ct = default)
        => throw new NotSupportedException();

    /// <summary>La cola due del test: todo lo sembrado en Items.</summary>
    public Task<List<Card>> ListDueAsync(DateTime ahora, IReadOnlyCollection<Guid>? subjectIds = null, IReadOnlyCollection<Guid>? topicIds = null, CancellationToken ct = default)
        => Task.FromResult(Items.ToList());

    public Task<int> CountDueAsync(DateTime ahora, IReadOnlyCollection<Guid>? subjectIds = null, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<Card>> ListForCalendarAsync(DateTime desde, DateTime hasta, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<Card>> ListAllWithNoteAndScheduleTrackedAsync(CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<Card>> ListByIdsWithNoteAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
        => throw new NotSupportedException();

    /// <summary>
    /// Proyección de urgencia del tablero: todas las tarjetas sembradas que tengan agenda y tema,
    /// mapeadas a <see cref="CardUrgencyInput"/> (igual que la consulta real, pero en memoria).
    /// </summary>
    public Task<int> CountReviewedBySubjectAsync(Guid subjectId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<CardUrgencyInput>> ListUrgencyInputsAsync(CancellationToken ct = default)
        => Task.FromResult(Items
            .Where(c => c.Schedule is not null && c.Note?.Topic is not null)
            .Select(c => new CardUrgencyInput(
                c.Id, c.Note!.TopicId, c.Note.Topic!.SubjectId, c.Schedule!.NextReview, c.Schedule.Interval))
            .ToList());
}

/// <summary>Consultas de estudio: solo GetRecentGradesAsync (señal de ilusión) tiene datos.</summary>
public class FakeStudyRepositoryParaSugerencias : IStudyRepository
{
    /// <summary>Calificaciones recientes por tarjeta, más reciente primero.</summary>
    public Dictionary<Guid, List<string>> CalificacionesRecientes { get; } = new();

    public Task<Dictionary<Guid, List<string>>> GetRecentGradesAsync(List<Guid> cardIds, CancellationToken ct = default)
    {
        var resultado = cardIds
            .Where(CalificacionesRecientes.ContainsKey)
            .ToDictionary(id => id, id => CalificacionesRecientes[id]);
        return Task.FromResult(resultado);
    }

    public Task<Dictionary<Guid, (int Fallos, int Total)>> GetFailureStatsAsync(CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<HardStartTopicDto>> GetTopicsByDifficultyAsync(CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<Card>> ListCardsByTopicsAsync(List<Guid> topicIds, CancellationToken ct = default)
        => throw new NotSupportedException();

    /// <summary>Todas las tarjetas del test (vencidas o no), para el colapso de urgencia por materia.</summary>
    public List<Card> TodasLasTarjetas { get; } = new();

    public Task<List<Card>> ListCardsByTopicsWithScheduleAsync(List<Guid> topicIds, CancellationToken ct = default)
        => Task.FromResult(TodasLasTarjetas
            .Where(c => c.Note != null && topicIds.Contains(c.Note.TopicId))
            .ToList());

    public Task<List<CardContext>> GetCardContextsAsync(CancellationToken ct = default)
        => Task.FromResult(TodasLasTarjetas
            .Where(c => c.Note?.Topic?.Subject != null)
            .Select(c => new CardContext(c.Id, c.Question, c.Note!.TopicId, c.Note.Topic!.Name, c.Note.Topic.Subject!.Name))
            .ToList());

    public Task<List<NoteWithoutCards>> GetNotesWithoutCardsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<ProblemFlag>> GetProblemFlagsAsync(CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<CardFailCount>> GetCardsFailedSinceEditAsync(int threshold, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<ReviewRequestFlag>> GetOpenReviewRequestsAsync(CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<Dictionary<Guid, List<DateTime>>> GetHitDatesSinceEditAsync(IReadOnlyCollection<Guid> cardIds, CancellationToken ct = default)
        => throw new NotSupportedException();
}

/// <summary>Servicio de estudio: solo la señal de dominio (temas dominados) tiene datos.</summary>
public class FakeStudyServiceParaSugerencias : IStudyService
{
    /// <summary>Temas dominados que devolverá GetMasteryAsync.</summary>
    public List<MasteredTopicDto> Dominados { get; } = new();

    public Task<MasterySignalsDto> GetMasteryAsync(CancellationToken ct = default)
        => Task.FromResult(new MasterySignalsDto(Dominados.ToList(), new List<StuckCardDto>()));

    /// <summary>El hard-start no interviene en la urgencia de repaso: vacío.</summary>
    public Task<List<HardStartTopicDto>> GetHardStartAsync(CancellationToken ct = default)
        => Task.FromResult(new List<HardStartTopicDto>());

    public Task<List<DueCardDto>> GetDeliberateAsync(CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<InterleavedSessionDto> GetInterleavedAsync(List<Guid> temaIds, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<NotesWithoutCardsDto> GetNotesWithoutCardsAsync(CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<ReportedCardDto>> GetReportedCardsAsync(CancellationToken ct = default)
        => throw new NotSupportedException();
}

/// <summary>Puente: pendientes y estimaciones vacíos (no afectan la urgencia de repaso).</summary>
public class FakeBridgeRepositoryParaSugerencias : IBridgeRepository
{
    public Task<List<ActionItemsByTopic>> GetActionItemsByTopicAsync(CancellationToken ct = default)
        => Task.FromResult(new List<ActionItemsByTopic>());

    public Task<List<TopicEstimate>> GetWorkEstimatesAsync(CancellationToken ct = default)
        => Task.FromResult(new List<TopicEstimate>());

    public Task<List<DaySession>> GetSessionsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<Dictionary<string, int>> GetGradesAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<(int Resolved, int Open)> GetActionItemsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<int> GetClosedRoundsAsync(DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<DateTime>> GetReviewLogDatesAsync(int cuantas, CancellationToken ct = default)
        => throw new NotSupportedException();
}

/// <summary>Velocidad fija (respaldo): el test no depende del historial real.</summary>
public class FakeReviewSpeedServiceParaSugerencias : IReviewSpeedService
{
    public Task<ReviewSpeedDto> CalculateAsync(CancellationToken ct = default)
        => Task.FromResult(new ReviewSpeedDto(30, 0, "respaldo"));
}
