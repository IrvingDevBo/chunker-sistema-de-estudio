using Chunker.Application.DTOs.Pomodoros;

namespace Chunker.Application.Interfaces;

/// <summary>
/// Consulta de la bitácora (Fase 12.3). Es una PROYECCIÓN con el contexto de la
/// sesión (tema, minutos de foco), no una entidad, así que vive en su propio
/// contrato igual que IStatsRepository / IMetricasRepository / IPuenteRepository.
/// </summary>
public interface IBitacoraRepository
{
    /// <summary>
    /// Entradas con bitácora no vacía de una materia, más recientes primero.
    /// El filtro por SubjectId es lo que impide por construcción que la bitácora
    /// de Estudio y la de Trabajo se mezclen: son materias distintas (D-96).
    /// </summary>
    Task<List<BitacoraEntradaDto>> ListBySubjectAsync(Guid subjectId, CancellationToken ct = default);
}
