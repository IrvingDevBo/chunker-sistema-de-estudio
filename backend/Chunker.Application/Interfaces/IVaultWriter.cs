namespace Chunker.Application.Interfaces;

/// <summary>
/// Puerto hacia la carpeta de entrada del Second Brain (Fase 1 del puente al vault).
/// Application define QUÉ hace falta (depositar y limpiar archivos); la escritura
/// real con System.IO vive en Infrastructure (FileSystemVaultWriter).
///
/// POR QUÉ ESTA FRONTERA: la lógica de exportación (compuerta, hash, idempotencia)
/// no debe depender del sistema de archivos. Con este puerto se prueba contra un
/// doble en memoria, igual que CalendarSynchronizer se prueba contra ICalendarProvider.
///
/// Es un puerto de "deja el archivo y olvídate": no lee del vault ni espera respuesta.
/// </summary>
public interface IVaultWriter
{
    /// <summary>
    /// Deposita el archivo de forma atómica: el vault nunca ve un .md a medio escribir.
    /// </summary>
    Task WriteAtomicAsync(string fileName, string content, CancellationToken ct = default);

    /// <summary>
    /// Quita un archivo previo del depósito (limpieza al cambiar de nombre).
    /// Best-effort: devuelve false si no existía o no se pudo quitar; nunca falla
    /// por ausencia, porque el vault pudo haberlo movido ya.
    /// </summary>
    Task<bool> TryDeleteAsync(string fileName, CancellationToken ct = default);
}
