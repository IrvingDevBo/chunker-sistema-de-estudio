using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Repositorio de videos: el genérico (<see cref="Repository{T}"/>) más el filtro por materia.
/// CONCEPTO: <c>Any()</c> sobre una colección = subconsulta EXISTS. Traduce "el video tiene alguna nota
/// cuyo tema pertenece a la materia" a SQL en UNA consulta, sin traer las notas a memoria (mismo criterio
/// que el resto de repositorios: el filtro corre en SQLite).
/// CONCEPTO: el filtro mira la materia de la NOTA (no del video): por eso el camino es Notes → Topic → SubjectId.
/// </summary>
public class VideoRepository : Repository<VideoReference>, IVideoRepository
{
    public VideoRepository(ChunkerDbContext context) : base(context) { }

    public async Task<List<VideoReference>> ListBySubjectAsync(Guid subjectId, CancellationToken ct = default) =>
        // AsNoTracking: lectura pura para la lista; los videos no se editan desde esta consulta.
        await Context.Set<VideoReference>()
            .Where(v => v.Notes.Any(n => n.Topic!.SubjectId == subjectId))
            .AsNoTracking()
            .ToListAsync(ct);
}
