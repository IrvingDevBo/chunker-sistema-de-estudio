namespace Chunker.Application.DTOs.Subjects;

/// <summary>
/// Cuerpo de <c>POST /api/subjects/{id}/pause</c> (B1, spec subject-pause). Las dos son OPCIONALES: la
/// pausa nunca se bloquea por faltar el motivo o la fecha de fin.
/// </summary>
public record PauseSubjectDto(string? Reason = null, DateTime? Until = null);
