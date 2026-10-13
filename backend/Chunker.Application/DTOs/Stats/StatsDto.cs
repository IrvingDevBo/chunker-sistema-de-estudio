namespace Chunker.Application.DTOs.Stats;

/// <summary>Pomodoros completados por materia (seguimiento, PRD §5.7).</summary>
public record SubjectStatsDto(string Subject, string? Color, int Pomodoros);

/// <summary>
/// Panel de seguimiento del MVP: racha ("don't break the chain"),
/// pomodoros, notas/tarjetas creadas y estado del repaso de hoy.
/// </summary>
public record StatsDto(
    int StreakDays,
    int PomodorosToday,
    int PomodorosThisWeek,
    int TotalNotes,
    int TotalCards,
    int PendingReviews,
    int ReviewsDoneToday,
    List<SubjectStatsDto> BySubject);
