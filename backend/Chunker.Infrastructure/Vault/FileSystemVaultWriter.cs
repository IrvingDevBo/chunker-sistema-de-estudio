using System.Text;
using Chunker.Application.Interfaces;
using Microsoft.Extensions.Options;

namespace Chunker.Infrastructure.Vault;

/// <summary>
/// Implementación de <see cref="IVaultWriter"/> sobre System.IO (Fase 1 del puente al vault).
///
/// CONCEPTO: escritura atómica por temporal + rename. POR QUÉ: el vault (Obsidian)
/// indexa cualquier .md en cuanto aparece. Si escribiéramos directo al .md final, el
/// vault podría leerlo a medio escribir. Escribimos primero a un archivo temporal con
/// extensión .tmp (que el vault ignora) y luego lo renombramos al .md: el .md aparece
/// ya completo, de golpe.
/// </summary>
public class FileSystemVaultWriter : IVaultWriter
{
    /// <summary>
    /// Sufijo del temporal. No termina en .md a propósito: el vault solo indexa .md.
    /// </summary>
    private const string SufijoTemporal = ".tmp";

    private readonly VaultSettings _settings;

    public FileSystemVaultWriter(IOptions<VaultSettings> settings)
    {
        _settings = settings.Value;
    }

    /// <summary>Nombre del archivo temporal para un nombre final dado.</summary>
    public static string TempNameFor(string fileName) => fileName + SufijoTemporal;

    public async Task WriteAtomicAsync(string fileName, string content, CancellationToken ct = default)
    {
        if (!_settings.IsConfigured)
            throw new InvalidOperationException(
                "La carpeta de entrada del vault no está configurada o no se puede escribir.");

        var temporal = Path.Combine(_settings.InboxPath, TempNameFor(fileName));
        var final = Path.Combine(_settings.InboxPath, fileName);

        // CONCEPTO: UTF-8 SIN BOM. POR QUÉ: un BOM al inicio rompería el frontmatter
        // (la primera línea debe ser '---') que el vault lee.
        await File.WriteAllTextAsync(temporal, content, new UTF8Encoding(false), ct);

        // CONCEPTO: rename con reemplazo. POR QUÉ: el paso que hace visible el archivo
        // es este move; antes de él, el .md final no existe (o es la versión anterior
        // completa). overwrite: true permite reexportar sobre el .md existente.
        File.Move(temporal, final, overwrite: true);
    }

    public Task<bool> TryDeleteAsync(string fileName, CancellationToken ct = default)
    {
        var ruta = Path.Combine(_settings.InboxPath, fileName);

        try
        {
            if (!File.Exists(ruta))
                return Task.FromResult(false);

            File.Delete(ruta);
            return Task.FromResult(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best-effort: un archivo bloqueado o sin permiso no debe tumbar la
            // reexportación; el peor caso es un duplicado que Irving limpia a mano.
            return Task.FromResult(false);
        }
    }
}
