namespace Chunker.Application.DTOs.Pomodoros;

/// <summary>
/// DTO de salida de una sesión Pomodoro.
///
/// Fase 7: <paramref name="Mode"/> ("Temporizador"|"Cronometro"),
/// <paramref name="ActualFocusSec"/>/<paramref name="ActualNotesSec"/> (lo que
/// realmente duró, no lo planeado) y <paramref name="SuggestedBreakMin"/>,
/// calculado con la tabla Flowtime cuando la sesión es de cronómetro y ya se
/// conocen los tiempos reales (null en el resto de casos).
/// </summary>
public record PomodoroSessionDto(
    Guid Id,
    Guid SubjectId,
    Guid TopicId,
    int FocusPhaseMin,
    int NotesPhaseMin,
    int OffScreenPhaseMin,
    DateTime StartedAt,
    DateTime? CompletedAt,
    string Mode,
    int? ActualFocusSec,
    int? ActualNotesSec,
    int? SuggestedBreakMin,
    // Fase 8.2 (modo Trabajo): apertura y cierre del bloque. Null en estudio.
    string? Goal = null,
    int? EstimatedMin = null,
    bool? Achieved = null,
    string? Journal = null,
    // Tarea 3.3/3.4 (design.md D1/D6): estado explícito del ciclo (serializado
    // en español vía EnumPersistence, igual que Mode) y la marca de pausa. El
    // frontend los necesita para saber si hay un ciclo pausado o pendiente de
    // cierre que retomar en vez de arrancar uno nuevo.
    string Status = "EnCurso",
    DateTime? PausedAt = null);

/// <summary>Respuesta de GET /pomodoros/descanso: cuánto descanso toca por lo trabajado (Fase 7.4).</summary>
public record SuggestedBreakDto(int WorkedMin, int BreakMin);
