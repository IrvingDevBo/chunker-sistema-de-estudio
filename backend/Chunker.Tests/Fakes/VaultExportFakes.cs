using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;

namespace Chunker.Tests.Fakes;

/// <summary>
/// Doble en memoria de <see cref="IVaultWriter"/>: guarda los archivos en un diccionario y
/// registra cada escritura y cada borrado. POR QUÉ: los tests de idempotencia afirman QUÉ se
/// escribió y QUÉ se limpió, sin tocar el disco (la escritura atómica real se prueba aparte en
/// FileSystemVaultWriterTests).
/// </summary>
public class FakeVaultWriter : IVaultWriter
{
    /// <summary>Archivos que "existen" en la carpeta de entrada: nombre → contenido.</summary>
    public Dictionary<string, string> Archivos { get; } = new();

    /// <summary>Cada llamada a WriteAtomicAsync, en orden.</summary>
    public List<string> Escrituras { get; } = new();

    /// <summary>Cada llamada a TryDeleteAsync, en orden (haya existido o no el archivo).</summary>
    public List<string> Borrados { get; } = new();

    public Task WriteAtomicAsync(string fileName, string content, CancellationToken ct = default)
    {
        Archivos[fileName] = content;
        Escrituras.Add(fileName);
        return Task.CompletedTask;
    }

    public Task<bool> TryDeleteAsync(string fileName, CancellationToken ct = default)
    {
        Borrados.Add(fileName);
        return Task.FromResult(Archivos.Remove(fileName));
    }
}

/// <summary>
/// Repositorio en memoria de <see cref="VaultExport"/>. Hereda el genérico y suma la búsqueda por
/// fuente (la llave lógica de la entidad polimórfica).
/// </summary>
public class FakeVaultExportRepository : FakeRepository<VaultExport>, IVaultExportRepository
{
    public Task<VaultExport?> FindAsync(Guid sourceId, CancellationToken ct = default)
        => Task.FromResult(Items.FirstOrDefault(e => e.SourceId == sourceId));

    public Task<List<VaultExport>> ListBySourceIdsAsync(IReadOnlyCollection<Guid> sourceIds, CancellationToken ct = default)
        => Task.FromResult(Items.Where(e => sourceIds.Contains(e.SourceId)).ToList());
}
