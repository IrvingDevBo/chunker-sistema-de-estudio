using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Consultas de rondas de práctica con sus relaciones. La ronda se lee RASTREADA
/// en GetDetalleAsync porque el servicio va a mutar sus respuestas (guardar mi
/// texto, cerrar la ronda) — leer-y-modificar exige tracking (lección del bug #5).
/// </summary>
public class RondaRepository : Repository<RondaPractica>, IRondaRepository
{
    public RondaRepository(ChunkerDbContext context) : base(context) { }

    public async Task<RondaPractica?> GetDetalleAsync(Guid id, CancellationToken ct = default) =>
        await Context.RondasPractica
            .Include(r => r.Temas)!.ThenInclude(t => t.Topic)
            .Include(r => r.Respuestas)!.ThenInclude(x => x.Card)!.ThenInclude(c => c!.Note)!.ThenInclude(n => n!.Topic)!.ThenInclude(t => t!.Subject)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<List<RondaPractica>> ListResumenAsync(CancellationToken ct = default) =>
        await Context.RondasPractica
            .AsNoTracking()
            .Include(r => r.Temas)!.ThenInclude(t => t.Topic)
            .Include(r => r.Respuestas)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

    public async Task<RondaPractica?> GetUltimaAbiertaAsync(CancellationToken ct = default) =>
        await Context.RondasPractica
            .AsNoTracking()
            .Include(r => r.Temas)!.ThenInclude(t => t.Topic)
            .Include(r => r.Respuestas)
            .Where(r => r.CerradaAt == null)
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(ct);
}
