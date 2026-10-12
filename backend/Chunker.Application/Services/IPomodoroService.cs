using Chunker.Application.DTOs.Notes;
using Chunker.Application.DTOs.Pomodoros;

namespace Chunker.Application.Services;

/// <summary>
/// Casos de uso del ciclo Pomodoro: iniciar, completar y descargar
/// distracciones. El TIMER vive en el frontend (es interacción de UI);
/// el backend solo registra los hechos: cuándo empezó, cuándo terminó,
/// qué pensamientos intrusos hubo.
/// </summary>
public interface IPomodoroService
{
    Task<PomodoroSessionDto> StartAsync(StartPomodoroDto dto, CancellationToken ct = default);

    /// <summary>Cierra el ciclo. Fase 7.3: acepta las duraciones reales medidas (opcionales).</summary>
    Task<PomodoroSessionDto> CompleteAsync(Guid id, CompletePomodoroDto? dto = null, CancellationToken ct = default);

    /// <summary>Fase 7.4: descanso sugerido (tabla Flowtime) para los segundos trabajados.</summary>
    DescansoSugeridoDto CalcularDescanso(int trabajadoSeg);
    Task<DistractionDto> AddDistractionAsync(Guid sessionId, CreateDistractionDto dto, CancellationToken ct = default);
    Task<List<DistractionDto>> GetDistractionsAsync(Guid sessionId, CancellationToken ct = default);

    /// <summary>
    /// Fase 12.3: entradas de bitácora de una materia, más recientes primero.
    /// Funciona igual para Estudio y para Trabajo: el filtro por SubjectId es lo
    /// que garantiza por construcción que las dos no se mezclen (D-96).
    /// </summary>
    Task<List<BitacoraEntradaDto>> GetBitacoraAsync(Guid subjectId, CancellationToken ct = default);

    /// <summary>Fase 12.3: la misma bitácora como UN documento markdown.</summary>
    Task<MarkdownExportDto> GetBitacoraMarkdownAsync(Guid subjectId, CancellationToken ct = default);
}
