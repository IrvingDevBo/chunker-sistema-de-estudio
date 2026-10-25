using Chunker.Application.DTOs.Subjects;
using Chunker.Domain.Entities;

namespace Chunker.Application.Mappings;

/// <summary>
/// CONCEPTO: Mapeo entidad ↔ DTO con MÉTODOS DE EXTENSIÓN (mapeo manual).
/// Decisión de alcance: se eligió mapeo manual en vez de AutoMapper porque
/// (1) el proyecto es educativo y así el mapeo es explícito y depurable,
/// (2) son pocas propiedades, y (3) evita una dependencia externa no
/// contemplada en las especificaciones. Si el modelo crece mucho, se puede
/// reevaluar (queda registrado en CONCEPTOS.md).
/// "this Subject s" convierte el método en extensión: se invoca como
/// s.ToDto(), como si fuera un método de la propia entidad.
/// </summary>
public static class SubjectMappings
{
    /// <summary>
    /// Entidad → DTO de salida. Los datos por materia (agregado + urgencia) son opcionales:
    /// el listado y el detalle los pasan; crear/editar no los tienen a mano, así que
    /// reciben el valor "sin datos" (0 repasos, fechas nulas, urgencia normal).
    /// POR QUÉ NO SON OBLIGATORIOS: el DTO de entrada no cambió y el mapeo de create/update
    /// sigue siendo una sola línea; los agregados son una lectura aparte (GROUP BY).
    /// </summary>
    public static SubjectDto ToDto(this Subject s, SubjectAggregate? agregado = null, string? urgencia = null) =>
        new(s.Id, s.Name, s.Description, s.Color, s.CreatedAt, s.Type.ToDb(),
            agregado?.ReviewsDue ?? 0,
            agregado?.NextReview,
            agregado?.LastActivity,
            urgencia ?? SuggestionUrgency.OnTime.Name(),
            agregado?.LastTopicId,
            agregado?.LastTopicName,
            s.CourseUrl,
            s.PausedAt,
            s.PauseUntil,
            s.PauseReason,
            // En REGRESO (ResumedAt no nulo) con más vencidas que el tope: se muestra el plan. Si ya
            // caben en el tope, no hay plan (la materia está activa aunque conserve ResumedAt).
            ReturnPlan: PlanDeRegreso(s, agregado?.ReviewsDue ?? 0));

    /// <summary>Plan de regreso para el DTO: solo cuando la materia está en regreso y aún no cabe en el tope.</summary>
    private static ReturnPlanDto? PlanDeRegreso(Subject s, int reviewsDue)
    {
        if (s.ResumedAt is null || Services.ReturnPlan.FitsInCap(reviewsDue)) return null;
        var (days, perDay) = Services.ReturnPlan.Summarize(reviewsDue);
        return new ReturnPlanDto(days, perDay);
    }

    public static Subject ToEntity(this CreateSubjectDto dto) => new()
    {
        Id = Guid.NewGuid(),
        Name = dto.Name.Trim(),
        Description = dto.Description?.Trim(),
        Color = dto.Color?.Trim(),
        // Fase 8.1: sin tipo explícito → Estudio (comportamiento de siempre).
        Type = EnumPersistence.TryParseSubjectType(dto.Type, true, out var tipo) ? tipo : SubjectType.Study,
        CreatedAt = DateTime.UtcNow
    };

    /// <summary>Aplica los cambios de un update sobre la entidad ya cargada.</summary>
    public static void ApplyTo(this UpdateSubjectDto dto, Subject s)
    {
        s.Name = dto.Name.Trim();
        s.Description = dto.Description?.Trim();
        s.Color = dto.Color?.Trim();
        // Si no viene tipo, se conserva el actual (no se degrada a Estudio).
        if (EnumPersistence.TryParseSubjectType(dto.Type, true, out var tipo))
            s.Type = tipo;
        // CONCEPTO: semántica de "campo ausente" en un PUT (como con Type). Null = el cliente no lo
        // mandó → se conserva. Cadena vacía = el usuario lo borró explícitamente → se limpia a null.
        // POR QUÉ: así editar el nombre desde otra pantalla (que no conoce la URL) no la borra en silencio.
        if (dto.CourseUrl is not null)
            s.CourseUrl = string.IsNullOrWhiteSpace(dto.CourseUrl) ? null : dto.CourseUrl.Trim();
    }
}
