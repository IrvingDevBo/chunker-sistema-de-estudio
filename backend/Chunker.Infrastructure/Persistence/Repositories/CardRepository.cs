using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

public class CardRepository : Repository<Card>, ICardRepository
{
    public CardRepository(ChunkerDbContext context) : base(context) { }

    public async Task<Card?> GetWithScheduleAsync(Guid id, CancellationToken ct = default) =>
        // Sin AsNoTracking: la agenda se va a MUTAR con SM-2 y persistir
        // (lección del bug #5 de la Fase 2: leer-y-modificar exige tracking).
        await Context.Cards
            .Include(c => c.Schedule)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<List<Card>> ListByNoteAsync(Guid noteId, CancellationToken ct = default) =>
        await Context.Cards
            .AsNoTracking()
            .Include(c => c.Schedule)
            .Where(c => c.NoteId == noteId)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync(ct);

    public async Task<List<Card>> ListDueAsync(
        DateTime ahora, IReadOnlyCollection<Guid>? subjectIds = null,
        IReadOnlyCollection<Guid>? topicIds = null, CancellationToken ct = default)
    {
        var consulta = Context.Cards
            .AsNoTracking()
            .Include(c => c.Schedule)
            .Include(c => c.Note)!.ThenInclude(n => n!.Topic)!.ThenInclude(t => t!.Subject)
            .Where(c => c.Schedule != null && c.Schedule.NextReview <= ahora);

        // FILTRO POR MATERIAS (D4). Qué: si llegan ids, se agrega
        // WHERE Topic.SubjectId IN (...) traducido a SQL. Por qué: filtrar en la base
        // no trae a memoria tarjetas de materias que no se van a repasar.
        // Null o vacío = camino de siempre (sin WHERE extra): el default no cambia.
        if (subjectIds is { Count: > 0 })
        {
            // ToList() materializa la colección para que EF la traduzca a IN (...).
            var ids = subjectIds.ToList();
            consulta = consulta.Where(c => ids.Contains(c.Note!.Topic!.SubjectId));
        }

        // FILTRO POR TEMAS (cierre guiado de ronda). Qué: WHERE Note.TopicId IN (...).
        // Por qué: "Calificá en repaso" desde una ronda debe acotar a los temas de la ronda.
        // Se encadena con el de materias => intersección (AND). Null o vacío = sin WHERE extra.
        if (topicIds is { Count: > 0 })
        {
            var tids = topicIds.ToList();
            consulta = consulta.Where(c => tids.Contains(c.Note!.TopicId));
        }

        // El orden por ProximoRepaso se conserva aquí; el BARAJADO entre materias
        // lo hace CardService (OrderBy random) sobre este resultado filtrado, así que
        // elegir un subconjunto no vuelve el repaso en bloques por materia.
        return await consulta
            .OrderBy(c => c.Schedule!.NextReview)
            .ToListAsync(ct);
    }

    public async Task<List<Card>> ListForCalendarAsync(
        DateTime desde, DateTime hasta, CancellationToken ct = default) =>
        // Incluye las YA vencidas (NextReview < desde) porque siguen
        // pendientes: aparecen en el calendario el día que tocan, no se pierden.
        await Context.Cards
            .AsNoTracking()
            .Include(c => c.Schedule)
            .Include(c => c.Note)!.ThenInclude(n => n!.Topic)!.ThenInclude(t => t!.Subject)
            .Where(c => c.Schedule != null && c.Schedule.NextReview <= hasta)
            .OrderBy(c => c.Schedule!.NextReview)
            .ToListAsync(ct);

    public async Task<int> CountDueAsync(
        DateTime ahora, IReadOnlyCollection<Guid>? subjectIds = null, CancellationToken ct = default)
    {
        // Camino de siempre (null o vacío): COUNT en SQL, sin joins. Contar en SQL,
        // no traer filas para contarlas en memoria.
        if (subjectIds is not { Count: > 0 })
            return await Context.ReviewSchedules.CountAsync(s => s.NextReview <= ahora, ct);

        // Con materias: el mismo criterio que la cola filtrada (Schedule→Card→Note→Topic),
        // así el badge y la cola nunca discrepan.
        var ids = subjectIds.ToList();
        return await Context.ReviewSchedules.CountAsync(
            s => s.NextReview <= ahora && ids.Contains(s.Card!.Note!.Topic!.SubjectId), ct);
    }
}
