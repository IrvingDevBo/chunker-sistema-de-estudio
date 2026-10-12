namespace Chunker.Application.DTOs.Plans;

/// <summary>
/// Ítem del plan: texto libre + ancla opcional a materia/tema. Se incluyen los
/// NOMBRES de materia/tema (no solo los ids) para que el tablero muestre el
/// acceso directo sin una segunda consulta.
/// </summary>
public record PlanItemDto(
    Guid Id,
    string Texto,
    Guid? SubjectId,
    string? SubjectNombre,
    Guid? TopicId,
    string? TopicNombre);

/// <summary>Plan de un día con sus 1–3 ítems. Fecha se serializa como "YYYY-MM-DD".</summary>
public record PlanDiarioDto(Guid Id, DateOnly Fecha, List<PlanItemDto> Items);

/// <summary>Entrada de un ítem al crear/editar un plan.</summary>
public record CreatePlanItemDto(string Texto, Guid? SubjectId, Guid? TopicId);

/// <summary>
/// Crear el plan de un día. Fecha opcional: si no viene, es HOY (el flujo
/// nocturno manda mañana). Un plan por fecha (POST duplicado → 409).
/// </summary>
public record CreatePlanDto(DateOnly? Fecha, List<CreatePlanItemDto> Items);

/// <summary>Reemplaza los ítems de un plan existente (la fecha no cambia).</summary>
public record UpdatePlanDto(List<CreatePlanItemDto> Items);
