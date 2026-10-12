using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

public class PlanRepository : Repository<PlanDiario>, IPlanRepository
{
    public PlanRepository(ChunkerDbContext context) : base(context) { }

    // Rastreado (sin AsNoTracking): estas cargas se editan (PUT reemplaza ítems),
    // lección del bug #5 — leer-y-modificar exige tracking.
    public async Task<PlanDiario?> GetByFechaWithDetailsAsync(DateOnly fecha, CancellationToken ct = default) =>
        await Context.PlanDiarios
            .Include(p => p.Items).ThenInclude(i => i.Subject)
            .Include(p => p.Items).ThenInclude(i => i.Topic)
            .FirstOrDefaultAsync(p => p.Fecha == fecha, ct);

    public async Task<PlanDiario?> GetByIdWithDetailsAsync(Guid id, CancellationToken ct = default) =>
        await Context.PlanDiarios
            .Include(p => p.Items).ThenInclude(i => i.Subject)
            .Include(p => p.Items).ThenInclude(i => i.Topic)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<bool> ExistsForFechaAsync(DateOnly fecha, CancellationToken ct = default) =>
        await Context.PlanDiarios.AnyAsync(p => p.Fecha == fecha, ct);
}
