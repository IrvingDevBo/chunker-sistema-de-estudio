using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Consultas del puente (Fase 10). Todo es agregación en SQL sobre datos que ya
/// existen — esta fase no añadió ni una columna.
///
/// ⚠️ LOS TIMESTAMPS DE LA BASE ESTÁN EN UTC. Verificado en la Fase 10 mirando
/// datos reales, no asumiéndolo: una sesión con StartedAt 2026-07-18 23:36 y
/// CompletedAt 2026-07-19 00:05 corresponde, con el desfase real de la máquina
/// (−4 h), a la tarde-noche del 18 en hora local. Por eso el servicio traduce
/// los bordes del día local a UTC ANTES de llamar aquí: si se filtrara por la
/// fecha "tal cual", todo lo estudiado después de las 20:00 se contaría como
/// del día siguiente y el registro diario quedaría mal pre-marcado.
/// </summary>
public class BridgeRepository : IBridgeRepository
{
    private readonly ChunkerDbContext _context;

    public BridgeRepository(ChunkerDbContext context) => _context = context;

    public async Task<List<DaySession>> GetSessionsAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        // Una sesión pertenece al día en que TERMINÓ; si se abandonó (sin
        // CompletedAt), al día en que empezó — es el único instante que tiene.
        var raw = await _context.PomodoroSessions
            .AsNoTracking()
            .Where(p =>
                (p.CompletedAt != null && p.CompletedAt >= fromUtc && p.CompletedAt <= toUtc) ||
                (p.CompletedAt == null && p.StartedAt >= fromUtc && p.StartedAt <= toUtc))
            .Select(p => new
            {
                p.SubjectId,
                Subject = p.Subject!.Name,
                Tipo = p.Subject.Type,
                // D7 (confirmacion-feedback-y-pausa-pomodoro): un `Incompleto`
                // (pendiente cerrado sin nota) también tiene CompletedAt seteado
                // pero NO es un ciclo logrado — el contrato del puente no cambia
                // de forma (sigue siendo un bool), solo el cálculo.
                Completed = p.Status == PomodoroStatus.Complete,
                // Respaldo a los minutos PLANEADOS cuando no hay medición real:
                // las sesiones anteriores a la Fase 7 no tienen FocoRealSeg.
                // Es el mismo criterio que usa MetricsRepository, para que los
                // dos números del sistema no se contradigan.
                FocoSeg = p.ActualFocusSec ?? p.FocusPhaseMin * 60,
                NotasSeg = p.ActualNotesSec ?? p.NotesPhaseMin * 60,
                Achieved = p.Achieved,
                Goal = p.Goal,
            })
            .ToListAsync(ct);

        return raw
            .Select(x => new DaySession(
                x.SubjectId, x.Subject, x.Tipo, x.Completed,
                x.FocoSeg / 60, x.NotasSeg / 60, x.Achieved, x.Goal))
            .ToList();
    }

    public async Task<Dictionary<string, int>> GetGradesAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        var raw = await _context.ReviewLogs
            .AsNoTracking()
            .Where(l => l.Date >= fromUtc && l.Date <= toUtc)
            .GroupBy(l => l.Grade)
            .Select(g => new { Grade = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        return raw.ToDictionary(x => x.Grade, x => x.Count);
    }

    public async Task<(int Resolved, int Open)> GetActionItemsAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        var resueltos = await _context.ActionItems
            .CountAsync(p => p.ResolvedAt != null && p.ResolvedAt >= fromUtc && p.ResolvedAt <= toUtc, ct);

        // Los abiertos NO se acotan al día: es el estado ACTUAL, no un suceso
        // del día (lo que sigue pendiente lo sigue estando).
        var abiertos = await _context.ActionItems.CountAsync(p => p.ResolvedAt == null, ct);

        return (resueltos, abiertos);
    }

    public Task<int> GetClosedRoundsAsync(
        DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        _context.PracticeRounds
            .CountAsync(r => r.ClosedAt != null && r.ClosedAt >= fromUtc && r.ClosedAt <= toUtc, ct);

    public async Task<List<DateTime>> GetReviewLogDatesAsync(int cuantas, CancellationToken ct = default) =>
        // Se traen las N más recientes y se devuelven en orden ASCENDENTE, que
        // es como hay que recorrerlas para restar consecutivas.
        (await _context.ReviewLogs
            .AsNoTracking()
            .OrderByDescending(l => l.Date)
            .Take(cuantas)
            .Select(l => l.Date)
            .ToListAsync(ct))
            .OrderBy(f => f)
            .ToList();

    public async Task<List<ActionItemsByTopic>> GetActionItemsByTopicAsync(CancellationToken ct = default)
    {
        var raw = await _context.ActionItems
            .AsNoTracking()
            .Where(p => p.ResolvedAt == null)
            .Select(p => new
            {
                p.TopicId,
                Topic = p.Topic!.Name,
                p.Topic.SubjectId,
                Subject = p.Topic.Subject!.Name,
                Tipo = p.Topic.Subject.Type,
                Text = p.Text,
                p.CreatedAt,
            })
            .ToListAsync(ct);

        return raw
            .GroupBy(x => x.TopicId)
            .Select(g =>
            {
                var primero = g.OrderBy(x => x.CreatedAt).First();
                return new ActionItemsByTopic(
                    g.Key, primero.Topic, primero.SubjectId, primero.Subject, primero.Tipo,
                    g.Count(), primero.Text);
            })
            .OrderByDescending(x => x.Open)
            .ToList();
    }

    public async Task<List<TopicEstimate>> GetWorkEstimatesAsync(CancellationToken ct = default)
    {
        var raw = await _context.Topics
            .AsNoTracking()
            .Where(t => t.EstimatedTimeMin != null && t.Subject!.Type == SubjectType.Work)
            .Select(t => new
            {
                t.Id,
                Topic = t.Name,
                t.SubjectId,
                Subject = t.Subject!.Name,
                Estimado = t.EstimatedTimeMin!.Value,
                // Mismo cálculo que /metricas: solo el FOCO de sesiones
                // completadas, con respaldo a los minutos planeados.
                RealSeg = _context.PomodoroSessions
                    .Where(p => p.TopicId == t.Id && p.Status == PomodoroStatus.Complete)
                    .Sum(p => (int?)(p.ActualFocusSec ?? p.FocusPhaseMin * 60)) ?? 0,
            })
            .ToListAsync(ct);

        return raw
            .Select(x => new TopicEstimate(x.Id, x.Topic, x.SubjectId, x.Subject, x.Estimado, x.RealSeg / 60))
            .Where(x => x.EstimatedMin > x.ActualMin)   // solo lo que aún no se consumió
            .OrderByDescending(x => x.EstimatedMin - x.ActualMin)
            .ToList();
    }
}
