using Chunker.Infrastructure.Vault;

namespace Chunker.Tests;

/// <summary>
/// Pruebas de <see cref="VaultSettings.IsConfigured"/> (Fase 1 del puente al vault).
/// Usan carpetas temporales propias; nunca tocan la ruta real del vault.
/// </summary>
public class VaultSettingsTests : IDisposable
{
    private readonly string _carpetaTemporal =
        Path.Combine(Path.GetTempPath(), "chunker-vault-settings-" + Guid.NewGuid().ToString("N"));

    public VaultSettingsTests() => Directory.CreateDirectory(_carpetaTemporal);

    public void Dispose()
    {
        if (Directory.Exists(_carpetaTemporal))
            Directory.Delete(_carpetaTemporal, recursive: true);
    }

    [Fact]
    public void RutaVaciaNoEstaConfigurada()
    {
        var settings = new VaultSettings { InboxPath = string.Empty };

        Assert.False(settings.IsConfigured);
    }

    [Fact]
    public void RutaSoloEspaciosNoEstaConfigurada()
    {
        var settings = new VaultSettings { InboxPath = "   " };

        Assert.False(settings.IsConfigured);
    }

    [Fact]
    public void CarpetaInexistenteNoEstaConfigurada()
    {
        var settings = new VaultSettings
        {
            InboxPath = Path.Combine(_carpetaTemporal, "no-existe")
        };

        Assert.False(settings.IsConfigured);
    }

    [Fact]
    public void CarpetaExistenteYEscribibleEstaConfigurada()
    {
        var settings = new VaultSettings { InboxPath = _carpetaTemporal };

        Assert.True(settings.IsConfigured);
    }
}
