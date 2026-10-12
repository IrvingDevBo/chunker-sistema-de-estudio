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

    public async Task<List<Card>> ListDueAsync(DateTime ahora, CancellationToken ct = default) =>
        await Context.Cards
            .AsNoTracking()
            .Include(c => c.Schedule)
            .Include(c => c.Note)!.ThenInclude(n => n!.Topic)!.ThenInclude(t => t!.Subject)
            .Where(c => c.Schedule != null && c.Schedule.ProximoRepaso <= ahora)
            .OrderBy(c => c.Schedule!.ProximoRepaso)
            .ToListAsync(ct);

    public async Task<List<Card>> ListParaCalendarioAsync(
        DateTime desde, DateTime hasta, CancellationToken ct = default) =>
        // Incluye las YA vencidas (ProximoRepaso < desde) porque siguen
        // pendientes: aparecen en el calendario el día que tocan, no se pierden.
        await Context.Cards
            .AsNoTracking()
            .Include(c => c.Schedule)
            .Include(c => c.Note)!.ThenInclude(n => n!.Topic)!.ThenInclude(t => t!.Subject)
            .Where(c => c.Schedule != null && c.Schedule.ProximoRepaso <= hasta)
            .OrderBy(c => c.Schedule!.ProximoRepaso)
            .ToListAsync(ct);

    public async Task<int> CountDueAsync(DateTime ahora, CancellationToken ct = default) =>
        // COUNT en SQL, no traer filas para contarlas en memoria.
        await Context.ReviewSchedules.CountAsync(s => s.ProximoRepaso <= ahora, ct);
}
