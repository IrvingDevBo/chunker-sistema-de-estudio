using Chunker.Application.DTOs.Pomodoros;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Fase 12.3: lee las bitácoras de una materia. Sin campo nuevo — se apoya en
/// `PomodoroSession.Bitacora`, que existe desde la Fase 8 y que a partir de la
/// Fase 12 escriben AMBOS modos (enmienda a D-56).
/// </summary>
public class JournalRepository : IJournalRepository
{
    private readonly ChunkerDbContext _context;

    public JournalRepository(ChunkerDbContext context) => _context = context;

    public async Task<List<JournalEntryDto>> ListBySubjectAsync(
        Guid subjectId, CancellationToken ct = default)
    {
        var raw = await _context.PomodoroSessions
            .AsNoTracking()
            .Where(p => p.SubjectId == subjectId)
            .Where(p => p.Journal != null && p.Journal != "")
            // Solo sesiones cerradas: una abierta todavía puede cambiar.
            .Where(p => p.CompletedAt != null)
            .Select(p => new
            {
                SessionId = p.Id,
                Date = p.CompletedAt!.Value,
                TemaNombre = p.Topic!.Name,
                // Mismo respaldo que /metricas y el puente: las sesiones
                // anteriores a la Fase 7 no tienen FocoRealSeg.
                FocoSeg = p.ActualFocusSec ?? p.FocusPhaseMin * 60,
                Content = p.Journal!,
                Goal = p.Goal,
                Achieved = p.Achieved,
                p.Status,
            })
            .ToListAsync(ct);

        return raw
            .Select(x => new JournalEntryDto(
                x.SessionId, x.Date, x.TemaNombre, x.FocoSeg / 60,
                x.Content, x.Goal, x.Achieved, x.Status.ToDb()))
            .OrderByDescending(x => x.Date)
            .ToList();
    }
}
