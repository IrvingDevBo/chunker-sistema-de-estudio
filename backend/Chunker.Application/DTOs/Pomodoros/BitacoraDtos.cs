namespace Chunker.Application.DTOs.Pomodoros;

/// <summary>
/// Una entrada de bitácora: lo que se registró al cerrar un bloque (Fase 12.3).
///
/// Sirve para los DOS modos y por eso no habla de "proyecto" ni de "video":
/// - en TRABAJO la escribe la fase `cierre` (qué avancé en este bloque),
/// - en ESTUDIO la escribe el botón "Guardar en bitácora" cuando el material
///   resultó procedimental y no había nada que memorizar.
///
/// `Logrado` solo viene con valor en Trabajo — es lo que distingue un caso del
/// otro sin necesidad de una etiqueta nueva (D-97).
/// </summary>
public record BitacoraEntradaDto(
    Guid SessionId,
    DateTime Fecha,
    string TemaNombre,
    int MinutosFoco,
    string Contenido,
    string? Objetivo,
    bool? Logrado);
