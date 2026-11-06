using Chunker.Application.DTOs.Study;
using Chunker.Application.Interfaces;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Implementa las consultas de práctica inteligente con agregación en SQL
/// (GROUP BY/COUNT) sobre ReviewLog y Cards. Aquí `ReviewLog` deja de ser una
/// simple bitácora y se vuelve INSUMO ACTIVO de la selección de estudio.
/// </summary>
public class StudyRepository : IStudyRepository
{
    private readonly ChunkerDbContext _context;

    public StudyRepository(ChunkerDbContext context) => _context = context;

    public async Task<Dictionary<Guid, (int Fallos, int Total)>> GetFailureStatsAsync(CancellationToken ct = default)
    {
        // "otraVez" y "dificil" cuentan como FALLO (lo que más cuesta). GROUP BY
        // en SQL; se proyecta a tipo ANÓNIMO (no a un record, por el bug #6:
        // EF no traduce el constructor de un record dentro de la proyección).
        var stats = await _context.ReviewLogs
            .GroupBy(l => l.CardId)
            .Select(g => new
            {
                CardId = g.Key,
                Total = g.Count(),
                Fallos = g.Count(l => l.Grade == "otraVez" || l.Grade == "dificil")
            })
            .ToListAsync(ct);

        return stats.ToDictionary(s => s.CardId, s => (s.Fallos, s.Total));
    }

    public async Task<Dictionary<Guid, List<string>>> GetRecentGradesAsync(
        List<Guid> cardIds, CancellationToken ct = default)
    {
        if (cardIds.Count == 0) return new();

        // Se traen los logs de esas tarjetas ordenados por fecha desc y se
        // agrupan en memoria (las tarjetas "due" son pocas — barato).
        var logs = await _context.ReviewLogs
            .AsNoTracking()
            .Where(l => cardIds.Contains(l.CardId))
            .OrderByDescending(l => l.Date)
            .Select(l => new { l.CardId, Grade = l.Grade })
            .ToListAsync(ct);

        return logs
            .GroupBy(l => l.CardId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Grade).ToList());
    }

    public async Task<List<HardStartTopicDto>> GetTopicsByDifficultyAsync(CancellationToken ct = default)
    {
        var raw = await _context.Topics
            .AsNoTracking()
            .Select(t => new
            {
                t.Id,
                Name = t.Name,
                t.SubjectId,
                SubjectName = t.Subject!.Name,
                Dificultad = t.Difficulty,
                Notes = t.Notes.Count,
                // Conteos en SQL (subconsultas), sin traer tarjetas: EN PRÁCTICA = ApprovedAt nulo.
                Cards = t.Notes.SelectMany(n => n.Cards).Count(),
                InPractice = t.Notes.SelectMany(n => n.Cards).Count(c => c.ApprovedAt == null)
            })
            // Dificultad desc con NULLS al final: se ordena primero por "tiene
            // dificultad" y luego por el valor.
            .OrderByDescending(t => t.Dificultad.HasValue)
            .ThenByDescending(t => t.Dificultad)
            .ThenBy(t => t.Name)
            .ToListAsync(ct);

        return raw
            .Select(t => new HardStartTopicDto(t.Id, t.Name, t.SubjectId, t.SubjectName, t.Dificultad, t.Notes, t.Cards, t.InPractice))
            .ToList();
    }

    public async Task<List<Card>> ListCardsByTopicsAsync(List<Guid> topicIds, CancellationToken ct = default) =>
        await _context.Cards
            .AsNoTracking()
            .Include(c => c.Note)!.ThenInclude(n => n!.Topic)!.ThenInclude(t => t!.Subject)
            .Where(c => c.Note != null && topicIds.Contains(c.Note.TopicId))
            .ToListAsync(ct);

    public async Task<List<Card>> ListCardsByTopicsWithScheduleAsync(List<Guid> topicIds, CancellationToken ct = default) =>
        await _context.Cards
            .AsNoTracking()
            .Include(c => c.Schedule)
            .Include(c => c.Note)!.ThenInclude(n => n!.Topic)!.ThenInclude(t => t!.Subject)
            .Where(c => c.Note != null && topicIds.Contains(c.Note.TopicId))
            .ToListAsync(ct);

    public async Task<List<CardContext>> GetCardContextsAsync(CancellationToken ct = default) =>
        // Proyección directa a la BD (no se traen entidades completas): cada
        // tarjeta con su tema y materia. Se materializa a un record en memoria
        // (EF no traduce el constructor de un record en la proyección — bug #6).
        (await _context.Cards
            .AsNoTracking()
            .Where(c => c.Note != null)
            .Select(c => new
            {
                c.Id,
                Question = c.Question,
                c.Note!.TopicId,
                TopicName = c.Note.Topic!.Name,
                SubjectName = c.Note.Topic.Subject!.Name
            })
            .ToListAsync(ct))
            .Select(x => new CardContext(x.Id, x.Question, x.TopicId, x.TopicName, x.SubjectName))
            .ToList();

    public async Task<List<NoteWithoutCards>> GetNotesWithoutCardsAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        (await _context.Notes
            .AsNoTracking()
            // El filtro que decide la señal: CERO tarjetas. Se traduce a un
            // NOT EXISTS, no a traer las tarjetas y contarlas en memoria.
            .Where(n => !n.Cards.Any())
            .Where(n => n.CreatedAt >= fromUtc && n.CreatedAt <= toUtc)
            // Solo materias de ESTUDIO: en un proyecto de Trabajo la nota es
            // bitácora de lo que hiciste, no material para repasar. Pedir
            // convertirla en flashcards sería justo lo contrario de su función.
            .Where(n => n.Topic!.Subject!.Type == SubjectType.Study)
            .Select(n => new
            {
                n.Id,
                Title = n.Title,
                n.TopicId,
                TopicName = n.Topic!.Name,
                n.Topic.SubjectId,
                SubjectName = n.Topic.Subject!.Name,
                n.CreatedAt,
            })
            .ToListAsync(ct))
            .Select(x => new NoteWithoutCards(
                x.Id, x.Title, x.TopicId, x.TopicName, x.SubjectId, x.SubjectName, x.CreatedAt))
            // Más reciente primero: lo fresco es lo que aún puedes convertir
            // sin releer la nota entera.
            .OrderByDescending(x => x.CreatedAt)
            .ToList();

    public async Task<List<ProblemFlag>> GetProblemFlagsAsync(CancellationToken ct = default) =>
        (await _context.RoundAnswers
            .AsNoTracking()
            // Solo las filas que marcan algo, y que aún apuntan a una tarjeta
            // viva (CardId es SetNull: si borraste la tarjeta, no hay nada que
            // corregir).
            .Where(r => r.QuestionFlagged || r.MetaphorFlagged)
            .Where(r => r.FlaggedAt != null)
            .Where(r => r.CardId != null && r.Card!.Note != null)
            .Select(r => new
            {
                CardId = r.CardId!.Value,
                Question = r.Card!.Question,
                r.Card.NoteId,
                r.Card.Note!.TopicId,
                TopicName = r.Card.Note.Topic!.Name,
                r.Card.Note.Topic.SubjectId,
                SubjectName = r.Card.Note.Topic.Subject!.Name,
                CardUpdatedAt = r.Card.UpdatedAt,
                QuestionFlagged = r.QuestionFlagged,
                MetaphorFlagged = r.MetaphorFlagged,
                Remark = r.Remark,
                FlaggedAt = r.FlaggedAt!.Value,
            })
            .ToListAsync(ct))
            .Select(x => new ProblemFlag(
                x.CardId, x.Question, x.NoteId, x.TopicId, x.TopicName,
                x.SubjectId, x.SubjectName, x.CardUpdatedAt,
                x.QuestionFlagged, x.MetaphorFlagged, x.Remark, x.FlaggedAt))
            .ToList();

    public async Task<Dictionary<Guid, List<DateTime>>> GetHitDatesSinceEditAsync(
        IReadOnlyCollection<Guid> cardIds, CancellationToken ct = default)
    {
        var ids = cardIds.ToList();
        var resultado = ids.ToDictionary(id => id, _ => new List<DateTime>());
        if (ids.Count == 0) return resultado;

        // Aciertos de ronda: "fue bien" posterior a la última edición de SU tarjeta (o a su creación).
        var deRonda = await _context.RoundAnswers
            .AsNoTracking()
            .Where(r => r.Result == RoundResult.Correct)
            .Where(r => r.CardId != null && ids.Contains(r.CardId.Value))
            .Where(r => r.CreatedAt > (r.Card!.UpdatedAt ?? r.Card.CreatedAt))
            .Select(r => new { CardId = r.CardId!.Value, Date = r.CreatedAt })
            .ToListAsync(ct);

        // Aciertos del repaso: "dificil" | "bien" | "facil", con el mismo corte. Se compara con lo que produce
        // Sm2Scheduler.Serialize (camelCase), no con literales inventados.
        var aciertos = new[] { Grade.Hard, Grade.Good, Grade.Easy }.Select(Sm2Scheduler.Serialize).ToList();
        var deRepaso = await _context.ReviewLogs
            .AsNoTracking()
            .Where(l => ids.Contains(l.CardId) && aciertos.Contains(l.Grade))
            .Where(l => l.Date > (l.Card!.UpdatedAt ?? l.Card.CreatedAt))
            .Select(l => new { l.CardId, Date = l.Date })
            .ToListAsync(ct);

        foreach (var x in deRonda) resultado[x.CardId].Add(x.Date);
        foreach (var x in deRepaso) resultado[x.CardId].Add(x.Date);
        return resultado;
    }

    public async Task<List<ReviewRequestFlag>> GetOpenReviewRequestsAsync(CancellationToken ct = default)
    {
        // Marca "revisar" abierta = pedida y sin edición posterior (misma regla que Card.IsReviewRequestOpen,
        // expresada en SQL porque la propiedad derivada no se traduce).
        var filas = await _context.Cards
            .AsNoTracking()
            .Where(c => c.ReviewRequestedAt != null && (c.UpdatedAt == null || c.UpdatedAt <= c.ReviewRequestedAt))
            .Where(c => c.Note != null)
            .Select(c => new
            {
                CardId = c.Id,
                c.Question,
                c.NoteId,
                c.Note!.TopicId,
                TopicName = c.Note.Topic!.Name,
                c.Note.Topic.SubjectId,
                SubjectName = c.Note.Topic.Subject!.Name,
                RequestedAt = c.ReviewRequestedAt!.Value,
            })
            .ToListAsync(ct);

        return filas
            .Select(x => new ReviewRequestFlag(
                x.CardId, x.Question, x.NoteId, x.TopicId, x.TopicName, x.SubjectId, x.SubjectName, x.RequestedAt))
            .ToList();
    }

    public async Task<List<CardFailCount>> GetCardsFailedSinceEditAsync(int threshold, CancellationToken ct = default)
    {
        // Respuestas "fallé" posteriores a la última edición de SU tarjeta (o a su creación si nunca
        // se editó). Se usa RoundAnswer.CreatedAt como fecha de la respuesta (= fecha de la ronda).
        // La base es chica: se traen las filas y se agrupan en memoria (mismo criterio que las marcas).
        var fallas = await _context.RoundAnswers
            .AsNoTracking()
            .Where(r => r.Result == RoundResult.Missed)
            .Where(r => r.CardId != null && r.Card!.Note != null)
            .Where(r => r.CreatedAt > (r.Card!.UpdatedAt ?? r.Card.CreatedAt))
            .Select(r => new
            {
                CardId = r.CardId!.Value,
                Question = r.Card!.Question,
                r.Card.NoteId,
                r.Card.Note!.TopicId,
                TopicName = r.Card.Note.Topic!.Name,
                r.Card.Note.Topic.SubjectId,
                SubjectName = r.Card.Note.Topic.Subject!.Name,
                r.CreatedAt,
            })
            .ToListAsync(ct);

        // D2 (flujos-diarios-completos): los "otraVez" del repaso también son fallas. Mismo corte: posteriores
        // a la última edición de la tarjeta (o a su creación). Se compara con lo que produce
        // Sm2Scheduler.Serialize (camelCase), no con un literal inventado.
        var otraVez = Sm2Scheduler.Serialize(Grade.Again);
        var fallasRepaso = await _context.ReviewLogs
            .AsNoTracking()
            .Where(l => l.Grade == otraVez)
            .Where(l => l.Card!.Note != null)
            .Where(l => l.Date > (l.Card!.UpdatedAt ?? l.Card.CreatedAt))
            .Select(l => new
            {
                CardId = l.CardId,
                Question = l.Card!.Question,
                l.Card.NoteId,
                l.Card.Note!.TopicId,
                TopicName = l.Card.Note.Topic!.Name,
                l.Card.Note.Topic.SubjectId,
                SubjectName = l.Card.Note.Topic.Subject!.Name,
                CreatedAt = l.Date,
            })
            .ToListAsync(ct);

        return fallas.Concat(fallasRepaso)
            .GroupBy(x => x.CardId)
            .Where(g => g.Count() >= threshold)
            .Select(g =>
            {
                var uno = g.First();
                return new CardFailCount(
                    g.Key, uno.Question, uno.NoteId, uno.TopicId, uno.TopicName,
                    uno.SubjectId, uno.SubjectName, g.Count(), g.Max(x => x.CreatedAt));
            })
            .ToList();
    }
}
