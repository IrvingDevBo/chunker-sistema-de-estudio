namespace Chunker.Application.DTOs.Stats;

/// <summary>Pomodoros completados por materia (seguimiento, PRD §5.7).</summary>
public record MateriaStatsDto(string Materia, string? Color, int Pomodoros);

/// <summary>
/// Panel de seguimiento del MVP: racha ("don't break the chain"),
/// pomodoros, notas/tarjetas creadas y estado del repaso de hoy.
/// </summary>
public record StatsDto(
    int RachaDias,
    int PomodorosHoy,
    int PomodorosSemana,
    int TotalNotas,
    int TotalTarjetas,
    int RepasosPendientes,
    int RepasosHechosHoy,
    List<MateriaStatsDto> PorMateria);
