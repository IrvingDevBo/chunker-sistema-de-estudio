namespace Chunker.Application.Services;

/// <summary>
/// CONCEPTO: fail-fast de arranque para aislar la base de PRUEBA de la REAL.
/// Una corrida de verificación (entorno "Testing") que por error apunte a
/// C:\chunker (la carpeta de datos real) o al nombre de archivo de dev
/// ("chunker.db") podría migrar/escribir sobre la base de Irving. Esta
/// función PURA decide si eso está pasando, para que el arranque pueda
/// abortar ANTES de tocar el disco (ver Program.cs, llamada antes de
/// Migrate). Es pura a propósito: sin leer el entorno ni el filesystem,
/// se puede testear con datos de entrada simples, sin infraestructura.
/// </summary>
public static class TestingDatabaseGuard
{
    private const string RealDataFolder = @"C:\chunker";
    private const string DevDatabaseFileName = "chunker.db";

    /// <summary>
    /// Devuelve true si, en entorno "Testing", la cadena de conexión apunta
    /// a una base PROTEGIDA (la real bajo C:\chunker, o el nombre de archivo
    /// de desarrollo "chunker.db" en cualquier otra ubicación). Fuera de
    /// "Testing" el guard no interviene: siempre devuelve false, porque no es
    /// su responsabilidad controlar otros entornos.
    /// </summary>
    public static bool IsProtectedDatabase(string? connectionString, string? environmentName)
    {
        // Gate por entorno: este guard solo existe para proteger las
        // verificaciones automáticas (Testing); en Development/Production
        // la base real ES la base esperada.
        if (!string.Equals(environmentName, "Testing", StringComparison.OrdinalIgnoreCase))
            return false;

        if (string.IsNullOrWhiteSpace(connectionString)) return false;

        // Mismo estilo de parseo que AsegurarDirectorioSqlite en Program.cs:
        // split por ';', busca el segmento "Data Source=..." y toma lo que
        // sigue al '='.
        var parte = connectionString.Split(';')
            .FirstOrDefault(p => p.TrimStart().StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase));
        var ruta = parte?.Split('=', 2)[1].Trim();
        if (string.IsNullOrWhiteSpace(ruta)) return false;

        var nombreArchivo = Path.GetFileName(ruta);

        // Caso 1: cualquier ruta ABSOLUTA bajo la carpeta de datos real.
        if (Path.IsPathRooted(ruta))
        {
            var rutaCompleta = Path.GetFullPath(ruta);
            var carpetaReal = Path.GetFullPath(RealDataFolder);
            if (rutaCompleta.StartsWith(carpetaReal + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || string.Equals(rutaCompleta, carpetaReal, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // Caso 2: el nombre de archivo de DEV por defecto, sea relativa o
        // absoluta en otra carpeta.
        if (string.Equals(nombreArchivo, DevDatabaseFileName, StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }
}
