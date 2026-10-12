using Chunker.Application.DTOs.Stats;
using Chunker.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Seguimiento (PRD §5.7): agregaciones directas sobre el contexto.
/// Cada consulta se traduce a COUNT/GROUP BY en SQLite — nunca se traen
/// filas completas para contarlas en memoria.
/// </summary>
public class StatsRepository : IStatsRepository
{
    private readonly ChunkerDbContext _context;

    public StatsRepository(ChunkerDbContext context) => _context = context;

    public async Task<StatsDto> GetStatsAsync(DateTime ahoraUtc, CancellationToken ct = default)
    {
        var hoy = ahoraUtc.Date;
        var inicioSemana = hoy.AddDays(-6); // ventana móvil de 7 días

        // --- Racha "don't break the chain" (técnica 10) ---
        // Días DISTINTOS (UTC) con al menos un pomodoro COMPLETADO.
        var diasConEstudio = await _context.PomodoroSessions
            .Where(p => p.CompletedAt != null)
            .Select(p => p.CompletedAt!.Value.Date)
            .Distinct()
            .OrderByDescending(d => d)
            .ToListAsync(ct);

        // La cadena cuenta hacia atrás desde hoy; si hoy aún no estudias,
        // la racha de ayer sigue viva (no se rompe hasta que el día termina).
        int racha = 0;
        var cursor = diasConEstudio.Contains(hoy) ? hoy : hoy.AddDays(-1);
        while (diasConEstudio.Contains(cursor))
        {
            racha++;
            cursor = cursor.AddDays(-1);
        }

        var pomodorosHoy = await _context.PomodoroSessions
            .CountAsync(p => p.CompletedAt != null && p.CompletedAt.Value.Date == hoy, ct);

        var pomodorosSemana = await _context.PomodoroSessions
            .CountAsync(p => p.CompletedAt != null && p.CompletedAt.Value.Date >= inicioSemana, ct);

        var totalNotas = await _context.Notes.CountAsync(ct);
        var totalTarjetas = await _context.Cards.CountAsync(ct);

        var repasosPendientes = await _context.ReviewSchedules
            .CountAsync(s => s.ProximoRepaso <= ahoraUtc, ct);

        var repasosHechosHoy = await _context.ReviewLogs
            .CountAsync(l => l.Fecha.Date == hoy, ct);

        // --- Pomodoros por materia (GROUP BY traducido a SQL) ---
        // Detalle de EF: el constructor posicional de un record NO es
        // traducible dentro de la proyección del GroupBy → primero se
        // proyecta a tipo ANÓNIMO (eso sí es SQL) y el mapeo al DTO se hace
        // en memoria sobre el resultado ya agregado (pocas filas).
        var porMateriaRaw = await _context.PomodoroSessions
            .Where(p => p.CompletedAt != null)
            .GroupBy(p => new { p.Subject!.Nombre, p.Subject.Color })
            .Select(g => new { g.Key.Nombre, g.Key.Color, Cantidad = g.Count() })
            .OrderByDescending(x => x.Cantidad)
            .ToListAsync(ct);
        var porMateria = porMateriaRaw
            .Select(x => new MateriaStatsDto(x.Nombre, x.Color, x.Cantidad))
            .ToList();

        return new StatsDto(
            racha, pomodorosHoy, pomodorosSemana,
            totalNotas, totalTarjetas,
            repasosPendientes, repasosHechosHoy,
            porMateria);
    }
}
