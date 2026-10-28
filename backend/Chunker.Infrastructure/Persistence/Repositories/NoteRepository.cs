using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// CONCEPTO: Include / ThenInclude (eager loading de EF Core).
/// Por defecto EF NO carga relaciones (evita traer media base de datos por
/// accidente). Aquí se piden explícitamente: tags, enlaces salientes CON la
/// nota destino (para su título → wikilink), y tema→materia (para el
/// frontmatter del markdown). Todo se resuelve en UNA consulta SQL con JOINs,
/// no en N+1 consultas.
/// </summary>
public class NoteRepository : Repository<Note>, INoteRepository
{
    public NoteRepository(ChunkerDbContext context) : base(context) { }

    public async Task<Note?> GetWithDetailsAsync(Guid id, CancellationToken ct = default) =>
        await Context.Notes
            .Include(n => n.Tags)
            .Include(n => n.OutgoingLinks).ThenInclude(l => l.To)
            .Include(n => n.Topic)!.ThenInclude(t => t!.Subject)
            .Include(n => n.Cards)   // Fase 3: bloque #flashcards del export y reconciliación del import
            .Include(n => n.Videos)  // Fase 4: sección de videos del export
            // Origen (change note-pomodoro-origin): join a la sesión y, desde ella, a SU tema (no
            // confundir con n.Topic arriba, que es el tema de la nota misma).
            .Include(n => n.PomodoroSession)!.ThenInclude(p => p!.Topic)
            .FirstOrDefaultAsync(n => n.Id == id, ct);

    public async Task<List<Note>> ListByTopicWithDetailsAsync(Guid topicId, CancellationToken ct = default) =>
        await Context.Notes
            .AsNoTracking()
            .Include(n => n.Tags)
            .Include(n => n.OutgoingLinks).ThenInclude(l => l.To)
            .Include(n => n.Topic)!.ThenInclude(t => t!.Subject)
            .Include(n => n.Cards)
            .Include(n => n.Videos)
            .Include(n => n.PomodoroSession)!.ThenInclude(p => p!.Topic)
            .Where(n => n.TopicId == topicId)
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync(ct);

    public async Task<List<Note>> ListBySubjectWithDetailsAsync(Guid subjectId, CancellationToken ct = default) =>
        await Context.Notes
            .AsNoTracking()
            .Include(n => n.Tags)
            .Include(n => n.OutgoingLinks).ThenInclude(l => l.To)
            .Include(n => n.Topic)!.ThenInclude(t => t!.Subject)
            .Include(n => n.Cards)
            .Include(n => n.Videos)
            .Include(n => n.PomodoroSession)!.ThenInclude(p => p!.Topic)
            .Where(n => n.Topic!.SubjectId == subjectId)
            // Agrupadas por tema y, dentro de cada uno, la más reciente primero:
            // al exportar una materia entera el orden importa para poder leerla.
            .OrderBy(n => n.Topic!.Name)
            .ThenByDescending(n => n.CreatedAt)
            .ToListAsync(ct);
}
