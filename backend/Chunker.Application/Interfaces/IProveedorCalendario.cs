namespace Chunker.Application.Interfaces;

/// <summary>
/// Puerto hacia un calendario externo (Fase 9). Application define QUÉ hace
/// falta; la implementación con la API de Google vive en Infrastructure.
///
/// POR QUÉ ESTA FRONTERA: sin ella, la lógica de "qué repasos enviar, en qué
/// ventana, cómo evitar duplicados" quedaría enredada con HTTP, OAuth y tipos
/// de Google — imposible de razonar y de probar sin salir a internet. Con el
/// puerto, esa lógica (SincronizadorCalendario) se ejecuta contra un doble de
/// prueba y se verifica de forma determinista. Es la misma regla de oro del
/// proyecto: las dependencias apuntan hacia adentro.
///
/// Nota: los eventos son de DÍA COMPLETO, por eso las fechas son DateOnly y no
/// DateTime — Chunker sugiere el día, tú decides la hora en Google.
/// </summary>
public interface IProveedorCalendario
{
    /// <summary>
    /// Devuelve el id del calendario dedicado "Chunker", creándolo solo si aún
    /// no existe (asegurar-si-no-existe). Nunca toca los demás calendarios.
    /// </summary>
    Task<string> AsegurarCalendarioAsync(CancellationToken ct = default);

    /// <summary>Crea el evento tentativo de día completo y devuelve su id.</summary>
    Task<string> CrearEventoAsync(
        string calendarioId, string titulo, DateOnly fecha, Guid cardId, CancellationToken ct = default);

    /// <summary>Mueve un evento existente a otra fecha (el repaso se recalculó).</summary>
    Task ActualizarFechaAsync(
        string calendarioId, string eventoId, DateOnly fecha, CancellationToken ct = default);

    /// <summary>Borra el evento. Debe tolerar que ya no exista (borrado a mano en Google).</summary>
    Task BorrarEventoAsync(string calendarioId, string eventoId, CancellationToken ct = default);
}
