using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Infrastructure.Persistence.Repositories;

/// <summary>
/// Implementación de <see cref="IVaultExportRepository"/> sobre EF Core.
///
/// CONCEPTO: consulta por llave lógica compuesta. POR QUÉ: <see cref="VaultExport"/> no tiene FK a
/// Note (es polimórfica); la búsqueda filtra por (SourceKind, SourceId), que es exactamente el
/// índice único de la tabla VaultExports. Así la consulta usa ese índice en vez de recorrer la tabla.
/// </summary>
public class VaultExportRepository : Repository<VaultExport>, IVaultExportRepository
{
    public VaultExportRepository(ChunkerDbContext context) : base(context) { }

    public async Task<VaultExport?> FindAsync(Guid sourceId, CancellationToken ct = default) =>
        // Sin AsNoTracking a propósito: el envío actualiza la fila y EF debe rastrearla.
        // Filtra solo por SourceId: hay una fila por nota aunque cambie su clase (el índice único sigue válido).
        await Context.VaultExports
            .FirstOrDefaultAsync(e => e.SourceId == sourceId, ct);

    public async Task<List<VaultExport>> ListBySourceIdsAsync(IReadOnlyCollection<Guid> sourceIds, CancellationToken ct = default) =>
        // AsNoTracking: esta lectura solo alimenta el estado de la lista; no se va a actualizar nada.
        // Contains sobre la lista de ids se traduce a un único "IN (...)": una sola ida a la base.
        await Context.VaultExports
            .AsNoTracking()
            .Where(e => sourceIds.Contains(e.SourceId))
            .ToListAsync(ct);
}
