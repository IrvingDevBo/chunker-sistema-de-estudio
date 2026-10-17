using Chunker.Application.DTOs.Subjects;
using Chunker.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Agregados por materia para <c>GET /subjects</c> (hub). Mismo criterio que
/// StatsRepository: cada agregado se traduce a GROUP BY en SQLite; nunca se traen
/// las tarjetas ni los pomodoros completos a memoria.
/// </summary>
public class SubjectRepository : ISubjectRepository
{
    private readonly ChunkerDbContext _context;

    public SubjectRepository(ChunkerDbContext context) => _context = context;

    public async Task<IReadOnlyList<SubjectAggregate>> GetAggregatesAsync(DateTime nowUtc, CancellationToken ct = default)
    {
        // --- Agenda de repaso por materia ---
        // CONCEPTO: GROUP BY sobre la cadena de navegación ReviewSchedule → Card →
        // Note → Topic, agrupando por Topic.SubjectId. Por qué: la materia NO está
        // directamente en la tarjeta; hay que subir por la cadena (Card.NoteId →
        // Note.TopicId → Topic.SubjectId), igual que CardRepository.
        // Por qué Sum(cond ? 1 : 0) y no Count(cond): es la forma que EF Core
        // traduce con seguridad a SQL (CASE WHEN dentro del SUM), y da 0 si ninguna cumple.
        var agenda = await _context.ReviewSchedules
            // FILTRO DE APROBACIÓN (change separar-practica-y-repaso-espaciado): el hub
            // refleja la RETENCIÓN, así que los agregados consideran solo tarjetas
            // APROBADAS. Las que siguen en práctica no cuentan como repaso pendiente ni
            // mueven el próximo repaso de la materia. Va antes del GROUP BY para que
            // tanto ReviewsDue como el Min(NextReview) las ignoren.
            .Where(r => r.Card!.ApprovedAt != null)
            .GroupBy(r => r.Card!.Note!.Topic!.SubjectId)
            .Select(g => new
            {
                SubjectId = g.Key,
                ReviewsDue = g.Sum(r => r.NextReview <= nowUtc ? 1 : 0),
                // Min sobre TODAS las tarjetas (vencidas o no): el próximo repaso es
                // la fecha más temprana de la materia, esté vencida o no.
                NextReview = g.Min(r => (DateTime?)r.NextReview),
            })
            .ToListAsync(ct);

        // --- Última actividad por materia ---
        // D6: max(StartedAt) SIN filtrar CompletedAt. "Actividad" = haber empezado a
        // estudiar la materia, aunque la sesión se haya abandonado.
        var actividad = await _context.PomodoroSessions
            .GroupBy(p => p.SubjectId)
            .Select(g => new
            {
                SubjectId = g.Key,
                LastActivity = g.Max(p => (DateTime?)p.StartedAt),
                // Último tema: id + nombre del pomodoro más reciente (mismo criterio que
                // LastActivity: StartedAt máximo, sin filtrar CompletedAt). Derivado por
                // consulta, sin columna nueva ni migración. Subconsulta correlacionada
                // que EF traduce a SQL; el nombre sale del Topic del propio pomodoro.
                Last = g.OrderByDescending(p => p.StartedAt)
                    .Select(p => new { p.TopicId, TopicName = p.Topic!.Name })
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        // --- Armado: una fila por CADA materia ---
        // CONCEPTO: LEFT JOIN en memoria sobre las pocas filas ya agregadas. Por qué:
        // las materias sin tarjetas ni pomodoros no aparecen en los GROUP BY; partir
        // de la lista de materias garantiza que todas figuren, con sus valores nulos/0.
        var agendaPorMateria = agenda.ToDictionary(x => x.SubjectId);
        var actividadPorMateria = actividad.ToDictionary(x => x.SubjectId);

        var materias = await _context.Subjects.Select(s => s.Id).ToListAsync(ct);

        return materias
            .Select(id =>
            {
                agendaPorMateria.TryGetValue(id, out var ag);
                actividadPorMateria.TryGetValue(id, out var act);
                return new SubjectAggregate(
                    id,
                    ag?.ReviewsDue ?? 0,
                    ag?.NextReview,
                    act?.LastActivity,
                    act?.Last?.TopicId,
                    act?.Last?.TopicName);
            })
            .ToList();
    }
}
