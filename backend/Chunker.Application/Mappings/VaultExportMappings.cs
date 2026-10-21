using Chunker.Application.Services;

namespace Chunker.Application.Mappings;

/// <summary>
/// Traducción del estado de exportación al valor que viaja en el JSON de la API.
///
/// CONCEPTO: valor congelado de API. POR QUÉ: la UI (tarea 6.1) compara estos textos para decidir el botón
/// ("Exportar", "✓ en el vault", "Reexportar"); si cambiaran, la pantalla quedaría desalineada en silencio.
/// Siguen el mismo estilo que los demás enums persistidos/expuestos ("Estudio", "Cronometro"): PascalCase en español.
/// Se registran en GLOSARIO.md (sección B) al cerrar la fase.
/// </summary>
public static class VaultExportMappings
{
    public static string ToDb(this VaultExportStatus estado) => estado switch
    {
        VaultExportStatus.NeverExported => "NuncaExportada",
        VaultExportStatus.UpToDate => "AlDia",
        VaultExportStatus.Changed => "ConCambios",
        _ => throw new ArgumentOutOfRangeException(nameof(estado))
    };
}
