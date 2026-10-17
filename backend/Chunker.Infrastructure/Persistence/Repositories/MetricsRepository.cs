using Chunker.Application.DTOs.Metrics;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Agregación estimado-vs-real (Fase 8.4). Una sola consulta con subconsultas
/// correlacionadas por tema: SQLite hace las sumas y los conteos; a memoria
/// solo llegan las pocas filas ya agregadas (mismo criterio que StatsRepository).
/// </summary>
public class MetricsRepository : IMetricsRepository
{
    private readonly ChunkerDbContext _context;

    public MetricsRepository(ChunkerDbContext context) => _context = context;

    public async Task<List<TopicMetricDto>> GetByTopicAsync(Guid subjectId, CancellationToken ct = default)
    {
        // Proyección a tipo ANÓNIMO, no al record: el constructor posicional de
        // un record no es traducible por EF (bug #6, Fase 4). El mapeo al DTO se
        // hace después, en memoria, sobre el resultado ya agregado.
        var raw = await _context.Topics
            .AsNoTracking()
            .Where(t => t.SubjectId == subjectId)
            .Select(t => new
            {
                t.Id,
                Name = t.Name,
                TiempoEstimadoMin = t.EstimatedTimeMin,
                // Tiempo REAL = suma del FOCO de las sesiones completadas.
                // - El tiempo de notas/cierre NO cuenta: la métrica es foco.
                // - Fallback a FaseFocoMin para sesiones anteriores a la Fase 7,
                //   que no tienen FocoRealSeg (aproximación explícita).
                // - El cast a int? evita el fallo de SUM sobre conjunto vacío
                //   (en SQL devuelve NULL, no 0).
                // D7 (confirmacion-feedback-y-pausa-pomodoro): Status == Complete, no
                // CompletedAt != null — un `Incompleto` también tiene CompletedAt.
                RealSeg = _context.PomodoroSessions
                    .Where(p => p.TopicId == t.Id && p.Status == PomodoroStatus.Complete)
                    .Sum(p => (int?)(p.ActualFocusSec ?? p.FocusPhaseMin * 60)) ?? 0,
                Blocks = _context.PomodoroSessions
                    .Count(p => p.TopicId == t.Id && p.Status == PomodoroStatus.Complete),
                // Solo tiene sentido en modo trabajo; en estudio queda en 0.
                Achieved = _context.PomodoroSessions
                    .Count(p => p.TopicId == t.Id && p.Status == PomodoroStatus.Complete && p.Achieved == true)
            })
            .ToListAsync(ct);

        return raw
            .Select(x => new TopicMetricDto(
                x.Id, x.Name, x.TiempoEstimadoMin,
                // Segundos → minutos al final (redondeo hacia abajo).
                x.RealSeg / 60,
                x.Blocks, x.Achieved))
            .OrderByDescending(m => m.ActualMin)
            .ThenBy(m => m.Name)
            .ToList();
    }
}
