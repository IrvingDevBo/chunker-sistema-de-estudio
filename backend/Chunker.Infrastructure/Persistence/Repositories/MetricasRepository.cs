using Chunker.Application.DTOs.Metricas;
using Chunker.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Agregación estimado-vs-real (Fase 8.4). Una sola consulta con subconsultas
/// correlacionadas por tema: SQLite hace las sumas y los conteos; a memoria
/// solo llegan las pocas filas ya agregadas (mismo criterio que StatsRepository).
/// </summary>
public class MetricasRepository : IMetricasRepository
{
    private readonly ChunkerDbContext _context;

    public MetricasRepository(ChunkerDbContext context) => _context = context;

    public async Task<List<MetricaTemaDto>> GetPorTemaAsync(Guid subjectId, CancellationToken ct = default)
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
                t.Nombre,
                t.TiempoEstimadoMin,
                // Tiempo REAL = suma del FOCO de las sesiones completadas.
                // - El tiempo de notas/cierre NO cuenta: la métrica es foco.
                // - Fallback a FaseFocoMin para sesiones anteriores a la Fase 7,
                //   que no tienen FocoRealSeg (aproximación explícita).
                // - El cast a int? evita el fallo de SUM sobre conjunto vacío
                //   (en SQL devuelve NULL, no 0).
                RealSeg = _context.PomodoroSessions
                    .Where(p => p.TopicId == t.Id && p.CompletedAt != null)
                    .Sum(p => (int?)(p.FocoRealSeg ?? p.FaseFocoMin * 60)) ?? 0,
                Bloques = _context.PomodoroSessions
                    .Count(p => p.TopicId == t.Id && p.CompletedAt != null),
                // Solo tiene sentido en modo trabajo; en estudio queda en 0.
                Logrados = _context.PomodoroSessions
                    .Count(p => p.TopicId == t.Id && p.CompletedAt != null && p.Logrado == true)
            })
            .ToListAsync(ct);

        return raw
            .Select(x => new MetricaTemaDto(
                x.Id, x.Nombre, x.TiempoEstimadoMin,
                // Segundos → minutos al final (redondeo hacia abajo).
                x.RealSeg / 60,
                x.Bloques, x.Logrados))
            .OrderByDescending(m => m.RealMin)
            .ThenBy(m => m.Nombre)
            .ToList();
    }
}
