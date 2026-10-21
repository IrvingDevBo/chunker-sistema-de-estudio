using Chunker.Infrastructure.Vault;
using Microsoft.Extensions.Options;

namespace Chunker.Tests;

/// <summary>
/// Casos borde de la capa de disco del vault (change add-vault-export, refuerzo del tester):
/// <see cref="FileSystemVaultWriter"/> y <see cref="VaultSettings.IsConfigured"/>. Todo ocurre en una
/// carpeta temporal propia; NUNCA en la ruta real del vault.
/// </summary>
public class VaultFileSystemBordesTests : IDisposable
{
    private readonly string _carpeta =
        Path.Combine(Path.GetTempPath(), "chunker-vault-bordes-" + Guid.NewGuid().ToString("N"));

    public VaultFileSystemBordesTests() => Directory.CreateDirectory(_carpeta);

    public void Dispose()
    {
        if (Directory.Exists(_carpeta))
            Directory.Delete(_carpeta, recursive: true);
    }

    [Fact]
    public async Task Escribir_Sin_Carpeta_Configurada_Lanza_Y_No_Crea_Nada()
    {
        // QUÉ: InboxPath vacío. POR QUÉ: la escritura nunca debe ir a un directorio por defecto del
        // sistema; sin configuración debe fallar de forma explícita y no dejar ningún archivo.
        var writer = new FileSystemVaultWriter(Options.Create(new VaultSettings { InboxPath = string.Empty }));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => writer.WriteAtomicAsync("Nota (source).md", "contenido"));

        Assert.Empty(Directory.GetFiles(_carpeta));
    }

    [Fact]
    public async Task El_Md_Se_Escribe_Sin_BOM_Para_Que_La_Primera_Linea_Sea_Los_Guiones()
    {
        // QUÉ: los primeros bytes del archivo son "---" y no el BOM UTF-8 (EF BB BF). POR QUÉ: el vault
        // lee el frontmatter desde la primera línea; un BOM la rompería sin ningún error visible.
        var writer = new FileSystemVaultWriter(Options.Create(new VaultSettings { InboxPath = _carpeta }));

        await writer.WriteAtomicAsync("Nota (source).md", "---\ntype: source\n---\n");

        var bytes = File.ReadAllBytes(Path.Combine(_carpeta, "Nota (source).md"));
        Assert.Equal((byte)'-', bytes[0]);
        Assert.Equal((byte)'-', bytes[1]);
        Assert.Equal((byte)'-', bytes[2]);
    }

    [Fact]
    public async Task Contenido_Con_Tildes_Y_Eñe_Se_Conserva_Intacto()
    {
        // QUÉ: texto en español con acentos. POR QUÉ: la codificación UTF-8 explícita debe leerse igual
        // de vuelta; un texto mal codificado sería un error silencioso en el vault.
        var writer = new FileSystemVaultWriter(Options.Create(new VaultSettings { InboxPath = _carpeta }));
        const string contenido = "Ñandú, máquina, ¿qué tal? — «comillas»";

        await writer.WriteAtomicAsync("Nota (source).md", contenido);

        Assert.Equal(contenido, File.ReadAllText(Path.Combine(_carpeta, "Nota (source).md")));
    }

    [Fact]
    public async Task Escribir_Dos_Veces_No_Deja_Temporales_Y_Conserva_La_Ultima_Version()
    {
        // QUÉ: reescritura del mismo nombre. POR QUÉ: el rename con overwrite debe reemplazar sin
        // dejar ".tmp" huérfanos, que el vault ignora pero que ensucian la carpeta.
        var writer = new FileSystemVaultWriter(Options.Create(new VaultSettings { InboxPath = _carpeta }));

        await writer.WriteAtomicAsync("Nota (source).md", "primera");
        await writer.WriteAtomicAsync("Nota (source).md", "segunda");

        Assert.Equal(new[] { "Nota (source).md" }, Directory.GetFiles(_carpeta).Select(Path.GetFileName));
        Assert.Equal("segunda", File.ReadAllText(Path.Combine(_carpeta, "Nota (source).md")));
    }

    [Fact]
    public void Ruta_Que_Apunta_A_Un_Archivo_No_Esta_Configurada()
    {
        // QUÉ: InboxPath es un archivo, no una carpeta. POR QUÉ: Directory.Exists devuelve false para un
        // archivo; la exportación debe mostrarse "no disponible" y no fallar al escribir.
        var archivo = Path.Combine(_carpeta, "no-es-carpeta.txt");
        File.WriteAllText(archivo, "x");
        var settings = new VaultSettings { InboxPath = archivo };

        Assert.False(settings.IsConfigured);
    }

    [Fact]
    public void Ruta_Con_Caracteres_Invalidos_No_Lanza_Y_No_Esta_Configurada()
    {
        // QUÉ: caracteres que Windows no admite en rutas. POR QUÉ: IsConfigured es una comprobación de
        // estado; debe responder false, no propagar una excepción que tumbe la pantalla de notas.
        var settings = new VaultSettings { InboxPath = Path.Combine(_carpeta, "ruta|inválida<>") };

        var configurado = settings.IsConfigured;

        Assert.False(configurado);
    }

    [Fact]
    public void La_Sonda_De_Escritura_No_Deja_Archivos_En_La_Carpeta()
    {
        // QUÉ: IsConfigured escribe y borra una sonda. POR QUÉ: la comprobación es de lectura para el
        // usuario; no debe dejar basura que el vault pudiera indexar.
        var settings = new VaultSettings { InboxPath = _carpeta };

        Assert.True(settings.IsConfigured);
        Assert.Empty(Directory.GetFiles(_carpeta));
    }
}
