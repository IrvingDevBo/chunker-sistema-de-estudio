namespace Chunker.Infrastructure.Vault;

/// <summary>
/// Ruta de la carpeta de entrada del Second Brain (Fase 1 del puente al vault),
/// leída por el patrón Options desde la sección "Vault" de la configuración.
///
/// POR QUÉ ES SOLO UNA RUTA: a diferencia de Google, el vault es una carpeta
/// local; no hay credenciales ni tokens que proteger. La ruta sí depende de la
/// máquina, por eso vive en configuración y no en el código.
/// </summary>
public class VaultSettings
{
    public const string SectionName = "Vault";

    /// <summary>Carpeta donde Chunker deposita los artefactos `type: source`.</summary>
    public string InboxPath { get; set; } = string.Empty;

    /// <summary>
    /// Configurado = hay ruta y la carpeta existe y admite escritura. Si no, la
    /// exportación se muestra "no disponible", sin tumbar el resto de la app.
    /// </summary>
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(InboxPath) && IsWritableDirectory();

    /// <summary>
    /// CONCEPTO: comprobación de escritura real (sonda). POR QUÉ: que la carpeta
    /// exista no basta; puede ser de solo lectura o estar bloqueada. La única
    /// forma fiable de saberlo es intentar escribir un archivo de prueba y
    /// borrarlo. Cualquier fallo de E/S significa "no configurado", nunca un error.
    /// </summary>
    private bool IsWritableDirectory()
    {
        try
        {
            if (!Directory.Exists(InboxPath))
                return false;

            var sonda = Path.Combine(InboxPath, $".chunker-sonda-{Guid.NewGuid():N}.tmp");
            File.WriteAllText(sonda, string.Empty);
            File.Delete(sonda);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                       or ArgumentException or NotSupportedException)
        {
            return false;
        }
    }
}
