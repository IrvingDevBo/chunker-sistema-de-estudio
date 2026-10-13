namespace Chunker.Application.DTOs.ActionItems;

/// <summary>
/// Un cabo suelto de una tarea/tema (Fase 8.3). <paramref name="ResolvedAt"/>
/// null = abierto (son los que se listan en la apertura del siguiente bloque).
/// </summary>
public record ActionItemDto(
    Guid Id,
    Guid TopicId,
    string Text,
    Guid? CreatedInSessionId,
    DateTime CreatedAt,
    DateTime? ResolvedAt);

/// <summary>
/// Crear un pendiente. <paramref name="CreatedInSessionId"/> es la traza opcional
/// del bloque en que nació (null si se anota desde la Biblioteca, fuera de sesión).
/// </summary>
public record CreateActionItemDto(string Text, Guid? CreatedInSessionId = null);
