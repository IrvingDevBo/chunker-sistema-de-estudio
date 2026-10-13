using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

public class PlanRepository : Repository<DailyPlan>, IPlanRepository
{
    public PlanRepository(ChunkerDbContext context) : base(context) { }

    // Rastreado (sin AsNoTracking): estas cargas se editan (PUT reemplaza ítems),
    // lección del bug #5 — leer-y-modificar exige tracking.
    public async Task<DailyPlan?> GetByDateWithDetailsAsync(DateOnly fecha, CancellationToken ct = default) =>
        await Context.DailyPlans
            .Include(p => p.Items).ThenInclude(i => i.Subject)
            .Include(p => p.Items).ThenInclude(i => i.Topic)
            .FirstOrDefaultAsync(p => p.Date == fecha, ct);

    public async Task<DailyPlan?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default) =>
        await Context.DailyPlans
            .Include(p => p.Items).ThenInclude(i => i.Subject)
            .Include(p => p.Items).ThenInclude(i => i.Topic)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<bool> ExistsForDateAsync(DateOnly fecha, CancellationToken ct = default) =>
        await Context.DailyPlans.AnyAsync(p => p.Date == fecha, ct);
}
