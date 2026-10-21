using Chunker.Domain.Entities;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Repositorio de filas de rastreo <see cref="VaultExport"/> (mismo patrón que <see cref="INoteRepository"/>).
///
/// POR QUÉ una consulta específica y no solo el genérico: la fila se identifica por la llave lógica
/// (SourceKind, SourceId), no por su Id. Esa búsqueda es la que usa el envío para decidir si
/// reescribe, y Infrastructure decide cómo resolverla (índice único de la tabla VaultExports).
/// </summary>
public interface IVaultExportRepository : IRepository<VaultExport>
{
    /// <summary>
    /// Devuelve la fila de rastreo de una nota (por su SourceId, SIN filtrar por clase), RASTREADA por EF:
    /// el envío la muta (clase, hash, nombre, fecha) y necesita que EF detecte esos cambios al confirmar.
    /// POR QUÉ sin clase: la clase no es identidad. Una nota cambia de recalled-chunk a reference y su
    /// fila debe ser la MISMA, para poder limpiar el archivo anterior.
    /// </summary>
    Task<VaultExport?> FindAsync(Guid sourceId, CancellationToken ct = default);

    /// <summary>
    /// Filas de rastreo de VARIAS fuentes en UNA sola consulta (sin rastrear: solo se leen para mostrar estado).
    /// POR QUÉ existe: la lista de notas de un tema necesita el estado de cada nota; pedir la fila nota por nota
    /// sería un N+1 (una consulta por nota). Así son una consulta por lista, sea cual sea el número de notas.
    /// </summary>
    Task<List<VaultExport>> ListBySourceIdsAsync(IReadOnlyCollection<Guid> sourceIds, CancellationToken ct = default);
}
