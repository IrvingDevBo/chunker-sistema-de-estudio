using Chunker.Application.DTOs.Subjects;

namespace Chunker.Application.Services;

/// <summary>Casos de uso CRUD de materias (nivel superior del chunking).</summary>
public interface ISubjectService
{
    Task<List<SubjectDto>> GetAllAsync(CancellationToken ct = default);
    Task<SubjectDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<SubjectDto> CreateAsync(CreateSubjectDto dto, CancellationToken ct = default);
    Task<SubjectDto> UpdateAsync(Guid id, UpdateSubjectDto dto, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Pausar una materia (B1, spec subject-pause): motivo y fecha de fin opcionales. NO cambia ninguna
    /// fecha de repaso. Devuelve la materia ya en pausa.
    /// </summary>
    Task<SubjectDto> PauseAsync(Guid id, PauseSubjectDto dto, CancellationToken ct = default);

    /// <summary>
    /// Retomar una materia (B1): si las vencidas caben en el tope (20) vuelve ACTIVA; si no, entra en
    /// REGRESO (ResumedAt marcado) y la materia muestra su plan. No cambia ninguna fecha de repaso.
    /// </summary>
    Task<SubjectDto> ResumeAsync(Guid id, CancellationToken ct = default);
}
