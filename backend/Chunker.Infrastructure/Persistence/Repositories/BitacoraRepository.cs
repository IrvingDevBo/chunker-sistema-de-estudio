using Chunker.Application.DTOs.Pomodoros;
using Chunker.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Fase 12.3: lee las bitácoras de una materia. Sin campo nuevo — se apoya en
/// `PomodoroSession.Bitacora`, que existe desde la Fase 8 y que a partir de la
/// Fase 12 escriben AMBOS modos (enmienda a D-56).
/// </summary>
public class BitacoraRepository : IBitacoraRepository
{
    private readonly ChunkerDbContext _context;

    public BitacoraRepository(ChunkerDbContext context) => _context = context;

    public async Task<List<BitacoraEntradaDto>> ListBySubjectAsync(
        Guid subjectId, CancellationToken ct = default)
    {
        var raw = await _context.PomodoroSessions
            .AsNoTracking()
            .Where(p => p.SubjectId == subjectId)
            .Where(p => p.Bitacora != null && p.Bitacora != "")
            // Solo sesiones cerradas: una abierta todavía puede cambiar.
            .Where(p => p.CompletedAt != null)
            .Select(p => new
            {
                SessionId = p.Id,
                Fecha = p.CompletedAt!.Value,
                TemaNombre = p.Topic!.Nombre,
                // Mismo respaldo que /metricas y el puente: las sesiones
                // anteriores a la Fase 7 no tienen FocoRealSeg.
                FocoSeg = p.FocoRealSeg ?? p.FaseFocoMin * 60,
                Contenido = p.Bitacora!,
                p.Objetivo,
                p.Logrado,
            })
            .ToListAsync(ct);

        return raw
            .Select(x => new BitacoraEntradaDto(
                x.SessionId, x.Fecha, x.TemaNombre, x.FocoSeg / 60,
                x.Contenido, x.Objetivo, x.Logrado))
            .OrderByDescending(x => x.Fecha)
            .ToList();
    }
}
