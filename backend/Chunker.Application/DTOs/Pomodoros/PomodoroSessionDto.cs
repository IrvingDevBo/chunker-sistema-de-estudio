namespace Chunker.Application.DTOs.Pomodoros;

/// <summary>
/// DTO de salida de una sesión Pomodoro.
///
/// Fase 7: <paramref name="Modo"/> ("Temporizador"|"Cronometro"),
/// <paramref name="FocoRealSeg"/>/<paramref name="NotasRealSeg"/> (lo que
/// realmente duró, no lo planeado) y <paramref name="DescansoSugeridoMin"/>,
/// calculado con la tabla Flowtime cuando la sesión es de cronómetro y ya se
/// conocen los tiempos reales (null en el resto de casos).
/// </summary>
public record PomodoroSessionDto(
    Guid Id,
    Guid SubjectId,
    Guid TopicId,
    int FaseFocoMin,
    int FaseNotasMin,
    int FaseSinPantallaMin,
    DateTime StartedAt,
    DateTime? CompletedAt,
    string Modo,
    int? FocoRealSeg,
    int? NotasRealSeg,
    int? DescansoSugeridoMin,
    // Fase 8.2 (modo Trabajo): apertura y cierre del bloque. Null en estudio.
    string? Objetivo = null,
    int? EstimadoMin = null,
    bool? Logrado = null,
    string? Bitacora = null);

/// <summary>Respuesta de GET /pomodoros/descanso: cuánto descanso toca por lo trabajado (Fase 7.4).</summary>
public record DescansoSugeridoDto(int TrabajadoMin, int DescansoMin);
