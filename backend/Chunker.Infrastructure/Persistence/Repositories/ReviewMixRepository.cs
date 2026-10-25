using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repositorio de mezclas: el genérico (<see cref="Repository{T}"/>) más la lectura con sus materias.
/// CONCEPTO: "Include" = carga ansiosa (eager loading) de la navegación. Sin él, m.Subjects llegaría
/// vacío. POR QUÉ aquí y no en el genérico: solo las mezclas necesitan el Include; el genérico se mantiene
/// simple para el resto de entidades.
/// </summary>
public class ReviewMixRepository : Repository<ReviewMix>, IReviewMixRepository
{
    public ReviewMixRepository(ChunkerDbContext context) : base(context) { }

    public async Task<List<ReviewMix>> ListWithSubjectsAsync(CancellationToken ct = default) =>
        // AsNoTracking: lectura pura para el listado; no se editan las mezclas desde esta consulta.
        await Context.Set<ReviewMix>()
            .Include(m => m.Subjects)
            // A1b: los temas con su materia, para listar "cada tema con el nombre de su materia".
            .Include(m => m.Topics).ThenInclude(mt => mt.Topic!).ThenInclude(t => t.Subject)
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .ToListAsync(ct);

    public async Task<ReviewMix?> GetWithDetailsAsync(Guid id, CancellationToken ct = default) =>
        await Context.Set<ReviewMix>()
            .Include(m => m.Subjects)
            .Include(m => m.Topics).ThenInclude(mt => mt.Topic!).ThenInclude(t => t.Subject)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id, ct);
}
