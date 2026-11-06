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

    public async Task<Dictionary<Guid, int>> CountInPracticeByTopicAsync(
        IReadOnlyCollection<Guid> topicIds, CancellationToken ct = default)
    {
        // EN PRÁCTICA = ApprovedAt nulo. GROUP BY en SQL sobre el tema de la nota;
        // solo los temas con al menos una en práctica vuelven (los demás → 0 afuera).
        var ids = topicIds.ToList();
        if (ids.Count == 0) return new();
        return await Context.Cards
            .Where(c => c.ApprovedAt == null && ids.Contains(c.Note!.TopicId))
            .GroupBy(c => c.Note!.TopicId)
            .Select(g => new { TopicId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TopicId, x => x.Count, ct);
    }

    public async Task<List<Card>> ListByTopicWithScheduleTrackedAsync(Guid topicId, CancellationToken ct = default) =>
        // RASTREADA (sin AsNoTracking): el servicio de temas va a mutar ApprovedAt
        // y, al aprobar, la agenda de las tarjetas sin historial (lección del bug #5).
        await Context.Cards
            .Include(c => c.Schedule)
            .Where(c => c.Note!.TopicId == topicId)
            .ToListAsync(ct);

    public async Task<List<Card>> ListDueAsync(
        DateTime ahora, IReadOnlyCollection<Guid>? subjectIds = null,
        IReadOnlyCollection<Guid>? topicIds = null, CancellationToken ct = default)
    {
        var consulta = Context.Cards
            .AsNoTracking()
            .Include(c => c.Schedule)
            .Include(c => c.Note)!.ThenInclude(n => n!.Topic)!.ThenInclude(t => t!.Subject)
            // FILTRO DE APROBACIÓN (change separar-practica-y-repaso-espaciado, D3):
            // la cola de repaso es RETENCIÓN, así que solo entran tarjetas APROBADAS
            // (ApprovedAt != null). Las que siguen en práctica —aunque estén vencidas—
            // no pertenecen a esta fase. Vive en el repositorio para que
            // SuggestionService y CalendarSynchronizer lo hereden sin tocarse.
            .Where(c => c.ApprovedAt != null)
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

    public async Task<List<Card>> ListAllWithNoteAndScheduleTrackedAsync(CancellationToken ct = default) =>
        // RASTREADA (sin AsNoTracking): el importador muta las tarjetas que resuelve por marcador.
        // La búsqueda del marcador (8 hex del Id) es en memoria: el Marker es una propiedad calculada,
        // no una columna. La base es chica (local-first), así que traer todas es aceptable (design D4).
        await Context.Cards
            .Include(c => c.Schedule)
            .Include(c => c.Note)
            .ToListAsync(ct);

    public async Task<List<CardUrgencyInput>> ListUrgencyInputsAsync(CancellationToken ct = default) =>
        // Solo las APROBADAS (el tablero y el puente miden retención) y solo las columnas de urgencia.
        // Proyectar en SQL evita traer pregunta/respuesta y las navegaciones completas (B5, design D9).
        await Context.Cards
            .AsNoTracking()
            .Where(c => c.ApprovedAt != null && c.Schedule != null)
            .Select(c => new CardUrgencyInput(
                c.Id,
                c.Note!.TopicId,
                c.Note.Topic!.SubjectId,
                c.Schedule!.NextReview,
                c.Schedule.Interval))
            .ToListAsync(ct);

    public async Task<int> CountReviewedBySubjectAsync(Guid subjectId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default) =>
        await Context.ReviewLogs
            .Where(l => l.Date >= fromUtc && l.Date < toUtc)
            .Where(l => l.Card!.Note!.Topic!.SubjectId == subjectId)
            .CountAsync(ct);

    public async Task<List<Card>> ListByIdsWithNoteAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default)
    {
        var lista = ids.ToList();
        if (lista.Count == 0) return new();
        return await Context.Cards
            .AsNoTracking()
            .Include(c => c.Schedule)
            .Include(c => c.Note)
            .Where(c => lista.Contains(c.Id))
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
            // Mismo filtro de aprobación que la cola: el calendario es RETENCIÓN, así
            // que una tarjeta en práctica (ApprovedAt nulo) no genera evento aunque
            // su agenda cayera en la ventana. CalendarSynchronizer lo hereda sin tocarse.
            .Where(c => c.ApprovedAt != null)
            .Where(c => c.Schedule != null && c.Schedule.NextReview <= hasta)
            .OrderBy(c => c.Schedule!.NextReview)
            .ToListAsync(ct);

    public async Task<List<DateTime>> ListFutureReviewDatesAsync(DateTime ahora, CancellationToken ct = default)
    {
        // Solo APROBADAS (retención), igual que la cola: las que siguen en práctica no tienen agenda real.
        // La base es chica: se traen las fechas y se agrupan por día local en el servicio.
        var fechas = await Context.ReviewSchedules
            .AsNoTracking()
            .Where(s => s.Card!.ApprovedAt != null && s.NextReview > ahora)
            .Select(s => s.NextReview)
            .ToListAsync(ct);
        return fechas.OrderBy(f => f).ToList();
    }

    public async Task<int> CountDueAsync(
        DateTime ahora, IReadOnlyCollection<Guid>? subjectIds = null, CancellationToken ct = default)
    {
        // El conteo debe COINCIDIR con la cola (ListDueAsync), así que aplica el
        // mismo filtro de aprobación: solo tarjetas APROBADAS (Card.ApprovedAt != null).

        // Camino de siempre (null o vacío): COUNT en SQL, sin joins. Contar en SQL,
        // no traer filas para contarlas en memoria.
        if (subjectIds is not { Count: > 0 })
            return await Context.ReviewSchedules.CountAsync(
                s => s.NextReview <= ahora && s.Card!.ApprovedAt != null, ct);

        // Con materias: el mismo criterio que la cola filtrada (Schedule→Card→Note→Topic),
        // así el badge y la cola nunca discrepan.
        var ids = subjectIds.ToList();
        return await Context.ReviewSchedules.CountAsync(
            s => s.NextReview <= ahora && s.Card!.ApprovedAt != null
                 && ids.Contains(s.Card!.Note!.Topic!.SubjectId), ct);
    }
}
