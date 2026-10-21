using Chunker.Application.Interfaces;
using Chunker.Infrastructure.Vault;
using Microsoft.Extensions.Options;

namespace Chunker.Tests;

/// <summary>
/// Prueba de integración de <see cref="IVaultWriter"/> contra el sistema de archivos
/// real, pero sobre una carpeta temporal propia (NUNCA la ruta real del vault).
/// Fase 1 del puente al vault: escritura atómica y limpieza best-effort.
/// </summary>
public class FileSystemVaultWriterTests : IDisposable
{
    private const string NombreFinal = "Hooks de React (source).md";

    private readonly string _inbox =
        Path.Combine(Path.GetTempPath(), "chunker-vault-writer-" + Guid.NewGuid().ToString("N"));

    public FileSystemVaultWriterTests() => Directory.CreateDirectory(_inbox);

    public void Dispose()
    {
        if (Directory.Exists(_inbox))
            Directory.Delete(_inbox, recursive: true);
    }

    private IVaultWriter CrearWriter() =>
        new FileSystemVaultWriter(Options.Create(new VaultSettings { InboxPath = _inbox }));

    [Fact]
    public async Task EscribeElMdFinalConTodoElContenido()
    {
        // CONCEPTO: escritura atómica (temp -> rename). POR QUÉ: el vault indexa cualquier
        // .md en cuanto aparece; el resultado observable debe ser el archivo completo.
        var writer = CrearWriter();

        await writer.WriteAtomicAsync(NombreFinal, "contenido completo");

        var ruta = Path.Combine(_inbox, NombreFinal);
        Assert.True(File.Exists(ruta));
        Assert.Equal("contenido completo", await File.ReadAllTextAsync(ruta));
    }

    [Fact]
    public async Task NoDejaArchivosTemporalesTrasEscribir()
    {
        // Tras el rename, solo debe quedar el .md final: el temporal desaparece.
        var writer = CrearWriter();

        await writer.WriteAtomicAsync(NombreFinal, "x");

        var archivos = Directory.GetFiles(_inbox).Select(f => Path.GetFileName(f)).ToArray();
        Assert.Equal(new[] { NombreFinal }, archivos);
    }

    [Fact]
    public void ElTemporalNoTieneExtensionMd()
    {
        // CONCEPTO: el temporal debe tener extensión distinta de .md. POR QUÉ: si el
        // temporal terminara en .md, el vault lo indexaría a medio escribir.
        var temporal = FileSystemVaultWriter.TempNameFor(NombreFinal);

        Assert.False(temporal.EndsWith(".md", StringComparison.OrdinalIgnoreCase));
        Assert.NotEqual(NombreFinal, temporal);
    }

    [Fact]
    public async Task ReemplazaElMdExistenteConElContenidoNuevo()
    {
        var writer = CrearWriter();
        await writer.WriteAtomicAsync(NombreFinal, "version 1");

        await writer.WriteAtomicAsync(NombreFinal, "version 2");

        Assert.Equal("version 2", await File.ReadAllTextAsync(Path.Combine(_inbox, NombreFinal)));
    }

    [Fact]
    public async Task LimpiezaBorraElArchivoPrevioYDevuelveTrue()
    {
        var writer = CrearWriter();
        await writer.WriteAtomicAsync("Titulo viejo (source).md", "x");

        var borrado = await writer.TryDeleteAsync("Titulo viejo (source).md");

        Assert.True(borrado);
        Assert.False(File.Exists(Path.Combine(_inbox, "Titulo viejo (source).md")));
    }

    [Fact]
    public async Task LimpiezaToleraQueElArchivoYaNoExista()
    {
        // CONCEPTO: best-effort. POR QUÉ: el vault puede haber movido o procesado el
        // archivo anterior; la limpieza no debe tumbar la reexportación.
        var writer = CrearWriter();

        var borrado = await writer.TryDeleteAsync("ya-no-esta (source).md");

        Assert.False(borrado);
    }
}
