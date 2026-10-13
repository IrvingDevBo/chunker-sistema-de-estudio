using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Consultas de rondas de práctica con sus relaciones. La ronda se lee RASTREADA
/// en GetDetalleAsync porque el servicio va a mutar sus respuestas (guardar mi
/// texto, cerrar la ronda) — leer-y-modificar exige tracking (lección del bug #5).
/// </summary>
public class RoundRepository : Repository<PracticeRound>, IRoundRepository
{
    public RoundRepository(ChunkerDbContext context) : base(context) { }

    public async Task<PracticeRound?> GetDetailAsync(Guid id, CancellationToken ct = default) =>
        await Context.PracticeRounds
            .Include(r => r.Topics)!.ThenInclude(t => t.Topic)
            .Include(r => r.Answers)!.ThenInclude(x => x.Card)!.ThenInclude(c => c!.Note)!.ThenInclude(n => n!.Topic)!.ThenInclude(t => t!.Subject)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<List<PracticeRound>> ListSummaryAsync(CancellationToken ct = default) =>
        await Context.PracticeRounds
            .AsNoTracking()
            .Include(r => r.Topics)!.ThenInclude(t => t.Topic)
            .Include(r => r.Answers)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

    public async Task<PracticeRound?> GetLatestOpenAsync(CancellationToken ct = default) =>
        await Context.PracticeRounds
            .AsNoTracking()
            .Include(r => r.Topics)!.ThenInclude(t => t.Topic)
            .Include(r => r.Answers)
            .Where(r => r.ClosedAt == null)
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(ct);
}
