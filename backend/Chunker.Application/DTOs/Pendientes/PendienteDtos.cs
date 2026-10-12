namespace Chunker.Application.DTOs.Pendientes;

/// <summary>
/// Un cabo suelto de una tarea/tema (Fase 8.3). <paramref name="ResueltoAt"/>
/// null = abierto (son los que se listan en la apertura del siguiente bloque).
/// </summary>
public record PendienteDto(
    Guid Id,
    Guid TopicId,
    string Texto,
    Guid? CreadoEnSesionId,
    DateTime CreatedAt,
    DateTime? ResueltoAt);

/// <summary>
/// Crear un pendiente. <paramref name="CreadoEnSesionId"/> es la traza opcional
/// del bloque en que nació (null si se anota desde la Biblioteca, fuera de sesión).
/// </summary>
public record CreatePendienteDto(string Texto, Guid? CreadoEnSesionId = null);
