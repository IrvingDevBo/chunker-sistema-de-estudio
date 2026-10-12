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
public class PuenteRepository : IPuenteRepository
{
    private readonly ChunkerDbContext _context;

    public PuenteRepository(ChunkerDbContext context) => _context = context;

    public async Task<List<SesionDelDia>> GetSesionesAsync(
        DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default)
    {
        // Una sesión pertenece al día en que TERMINÓ; si se abandonó (sin
        // CompletedAt), al día en que empezó — es el único instante que tiene.
        var raw = await _context.PomodoroSessions
            .AsNoTracking()
            .Where(p =>
                (p.CompletedAt != null && p.CompletedAt >= desdeUtc && p.CompletedAt <= hastaUtc) ||
                (p.CompletedAt == null && p.StartedAt >= desdeUtc && p.StartedAt <= hastaUtc))
            .Select(p => new
            {
                p.SubjectId,
                Materia = p.Subject!.Nombre,
                Tipo = p.Subject.Tipo,
                Completada = p.CompletedAt != null,
                // Respaldo a los minutos PLANEADOS cuando no hay medición real:
                // las sesiones anteriores a la Fase 7 no tienen FocoRealSeg.
                // Es el mismo criterio que usa MetricasRepository, para que los
                // dos números del sistema no se contradigan.
                FocoSeg = p.FocoRealSeg ?? p.FaseFocoMin * 60,
                NotasSeg = p.NotasRealSeg ?? p.FaseNotasMin * 60,
                p.Logrado,
                p.Objetivo,
            })
            .ToListAsync(ct);

        return raw
            .Select(x => new SesionDelDia(
                x.SubjectId, x.Materia, x.Tipo, x.Completada,
                x.FocoSeg / 60, x.NotasSeg / 60, x.Logrado, x.Objetivo))
            .ToList();
    }

    public async Task<Dictionary<string, int>> GetCalificacionesAsync(
        DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default)
    {
        var raw = await _context.ReviewLogs
            .AsNoTracking()
            .Where(l => l.Fecha >= desdeUtc && l.Fecha <= hastaUtc)
            .GroupBy(l => l.Calificacion)
            .Select(g => new { Calificacion = g.Key, Cuantas = g.Count() })
            .ToListAsync(ct);

        return raw.ToDictionary(x => x.Calificacion, x => x.Cuantas);
    }

    public async Task<(int Resueltos, int Abiertos)> GetPendientesAsync(
        DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default)
    {
        var resueltos = await _context.Pendientes
            .CountAsync(p => p.ResueltoAt != null && p.ResueltoAt >= desdeUtc && p.ResueltoAt <= hastaUtc, ct);

        // Los abiertos NO se acotan al día: es el estado ACTUAL, no un suceso
        // del día (lo que sigue pendiente lo sigue estando).
        var abiertos = await _context.Pendientes.CountAsync(p => p.ResueltoAt == null, ct);

        return (resueltos, abiertos);
    }

    public Task<int> GetRondasCerradasAsync(
        DateTime desdeUtc, DateTime hastaUtc, CancellationToken ct = default) =>
        _context.RondasPractica
            .CountAsync(r => r.CerradaAt != null && r.CerradaAt >= desdeUtc && r.CerradaAt <= hastaUtc, ct);

    public async Task<List<DateTime>> GetFechasReviewLogAsync(int cuantas, CancellationToken ct = default) =>
        // Se traen las N más recientes y se devuelven en orden ASCENDENTE, que
        // es como hay que recorrerlas para restar consecutivas.
        (await _context.ReviewLogs
            .AsNoTracking()
            .OrderByDescending(l => l.Fecha)
            .Take(cuantas)
            .Select(l => l.Fecha)
            .ToListAsync(ct))
            .OrderBy(f => f)
            .ToList();

    public async Task<List<PendientesPorTema>> GetPendientesPorTemaAsync(CancellationToken ct = default)
    {
        var raw = await _context.Pendientes
            .AsNoTracking()
            .Where(p => p.ResueltoAt == null)
            .Select(p => new
            {
                p.TopicId,
                Tema = p.Topic!.Nombre,
                p.Topic.SubjectId,
                Materia = p.Topic.Subject!.Nombre,
                Tipo = p.Topic.Subject.Tipo,
                p.Texto,
                p.CreatedAt,
            })
            .ToListAsync(ct);

        return raw
            .GroupBy(x => x.TopicId)
            .Select(g =>
            {
                var primero = g.OrderBy(x => x.CreatedAt).First();
                return new PendientesPorTema(
                    g.Key, primero.Tema, primero.SubjectId, primero.Materia, primero.Tipo,
                    g.Count(), primero.Texto);
            })
            .OrderByDescending(x => x.Abiertos)
            .ToList();
    }

    public async Task<List<EstimacionTema>> GetEstimacionesTrabajoAsync(CancellationToken ct = default)
    {
        var raw = await _context.Topics
            .AsNoTracking()
            .Where(t => t.TiempoEstimadoMin != null && t.Subject!.Tipo == TipoMateria.Trabajo)
            .Select(t => new
            {
                t.Id,
                Tema = t.Nombre,
                t.SubjectId,
                Materia = t.Subject!.Nombre,
                Estimado = t.TiempoEstimadoMin!.Value,
                // Mismo cálculo que /metricas: solo el FOCO de sesiones
                // completadas, con respaldo a los minutos planeados.
                RealSeg = _context.PomodoroSessions
                    .Where(p => p.TopicId == t.Id && p.CompletedAt != null)
                    .Sum(p => (int?)(p.FocoRealSeg ?? p.FaseFocoMin * 60)) ?? 0,
            })
            .ToListAsync(ct);

        return raw
            .Select(x => new EstimacionTema(x.Id, x.Tema, x.SubjectId, x.Materia, x.Estimado, x.RealSeg / 60))
            .Where(x => x.EstimadoMin > x.RealMin)   // solo lo que aún no se consumió
            .OrderByDescending(x => x.EstimadoMin - x.RealMin)
            .ToList();
    }
}
