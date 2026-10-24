using Chunker.Application.Common;
using Chunker.Application.DTOs.Stats;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Seguimiento (PRD §5.7): agregaciones directas sobre el contexto.
/// Cada consulta se traduce a COUNT/GROUP BY en SQLite — nunca se traen
/// filas completas para contarlas en memoria.
///
/// Excepción deliberada (G3): "hoy", la racha y la semana se miden en el DÍA
/// LOCAL del usuario. SQLite no conoce la zona, así que los instantes UTC de
/// pomodoros completados se traen (solo la fecha de cierre, una columna) y se
/// agrupan en memoria por día local. Los repasos de hoy sí se cuentan en SQL,
/// con el rango UTC del día local ya calculado.
/// </summary>
public class StatsRepository : IStatsRepository
{
    private readonly ChunkerDbContext _context;

    public StatsRepository(ChunkerDbContext context) => _context = context;

    public async Task<StatsDto> GetStatsAsync(DateTime nowUtc, TimeZoneInfo? zone = null, CancellationToken ct = default)
    {
        var zona = zone ?? TimeZoneInfo.Local;
        var hoy = LocalDay.Today(nowUtc, zona);
        var inicioSemana = hoy.AddDays(-6); // ventana móvil de 7 días

        // --- Pomodoros completados: instantes UTC, agrupados por día local ---
        // D7 (confirmacion-feedback-y-pausa-pomodoro): filtra por Status, no por
        // CompletedAt != null — un `Incompleto` (pendiente cerrado sin nota)
        // también tiene CompletedAt seteado, pero NO es un ciclo logrado.
        var completadosUtc = await _context.PomodoroSessions
            .Where(p => p.Status == PomodoroStatus.Complete && p.CompletedAt != null)
            .Select(p => p.CompletedAt!.Value)
            .ToListAsync(ct);

        var diasLocales = completadosUtc
            .Select(c => LocalDay.Today(c, zona))
            .ToList();

        // --- Racha "don't break the chain" (técnica 10) ---
        // Días LOCALES DISTINTOS con al menos un pomodoro completado.
        // La cadena cuenta hacia atrás desde hoy; si hoy aún no estudias,
        // la racha de ayer sigue viva (no se rompe hasta que el día termina).
        var diasConEstudio = diasLocales.ToHashSet();
        int racha = 0;
        var cursor = diasConEstudio.Contains(hoy) ? hoy : hoy.AddDays(-1);
        while (diasConEstudio.Contains(cursor))
        {
            racha++;
            cursor = cursor.AddDays(-1);
        }

        var pomodorosHoy = diasLocales.Count(d => d == hoy);
        var pomodorosSemana = diasLocales.Count(d => d >= inicioSemana);

        var totalNotas = await _context.Notes.CountAsync(ct);
        var totalTarjetas = await _context.Cards.CountAsync(ct);

        // Repasos pendientes = mismo predicado que la cola sin filtro
        // (CardRepository.CountDueAsync) y que ReviewsDue por materia: solo
        // tarjetas APROBADAS y vencidas. POR QUÉ: una tarjeta en práctica todavía
        // no entró a la retención (scoped-review); contarla aquí hacía que el
        // tablero dijera 5 mientras la cola entregaba 4 (polish-ui-and-ux, D3).
        var repasosPendientes = await _context.ReviewSchedules
            .CountAsync(s => s.NextReview <= nowUtc && s.Card!.ApprovedAt != null, ct);

        // Rango UTC del día local: un repaso de las 19:00 locales cae en otro día UTC,
        // por eso no se compara con .Date.
        var (desdeHoyUtc, hastaHoyUtc) = LocalDay.UtcRange(hoy, zona);
        var repasosHechosHoy = await _context.ReviewLogs
            .CountAsync(l => l.Date >= desdeHoyUtc && l.Date <= hastaHoyUtc, ct);

        // --- Pomodoros por materia (GROUP BY traducido a SQL) ---
        // Detalle de EF: el constructor posicional de un record NO es
        // traducible dentro de la proyección del GroupBy → primero se
        // proyecta a tipo ANÓNIMO (eso sí es SQL) y el mapeo al DTO se hace
        // en memoria sobre el resultado ya agregado (pocas filas).
        var porMateriaRaw = await _context.PomodoroSessions
            .Where(p => p.Status == PomodoroStatus.Complete)
            .GroupBy(p => new { Name = p.Subject!.Name, p.Subject.Color })
            .Select(g => new { g.Key.Name, g.Key.Color, Cantidad = g.Count() })
            .OrderByDescending(x => x.Cantidad)
            .ToListAsync(ct);
        var porMateria = porMateriaRaw
            .Select(x => new SubjectStatsDto(x.Name, x.Color, x.Cantidad))
            .ToList();

        return new StatsDto(
            racha, pomodorosHoy, pomodorosSemana,
            totalNotas, totalTarjetas,
            repasosPendientes, repasosHechosHoy,
            porMateria);
    }
}
