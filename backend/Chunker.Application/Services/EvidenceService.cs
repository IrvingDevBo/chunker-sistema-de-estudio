using Chunker.Application.DTOs.Bridge;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

/// <summary>Qué pasó realmente un día (Fase 10.2).</summary>
public interface IEvidenceService
{
    Task<EvidenceDto> GetAsync(DateOnly localDate, CancellationToken ct = default);
}

/// <summary>
/// Arma la evidencia de un día en FECHA LOCAL (Fase 10.2).
///
/// ⚠️ EL PUNTO DELICADO DE ESTA FASE. Los timestamps de la base están en UTC
/// (verificado con datos reales, no supuesto), pero "lo que hice hoy" es el día
/// natural de una persona. En Bolivia (UTC−4) todo lo estudiado después de las
/// 20:00 cae, en UTC, en el día siguiente: si el puente filtrara por la fecha
/// tal cual está guardada, el registro diario del planificador quedaría mal
/// pre-marcado justo en las horas en que Irving más estudia.
///
/// Por eso aquí se traducen los BORDES del día local a instantes UTC una sola
/// vez, y las consultas reciben ya ese rango.
///
/// No se fija ninguna zona horaria en el código: se usa la del servidor. Poner
/// "America/La_Paz" no arreglaría nada y añadiría un modo de fallo (los
/// identificadores difieren entre Windows y Linux), y Bolivia no tiene horario
/// de verano.
/// </summary>
public class EvidenceService : IEvidenceService
{
    private readonly IBridgeRepository _bridge;

    public EvidenceService(IBridgeRepository bridge) => _bridge = bridge;

    /// <summary>
    /// Convierte un día local completo al rango de instantes UTC equivalente.
    /// Público y estático para poder verificarlo aparte.
    /// </summary>
    public static (DateTime FromUtc, DateTime ToUtc) LocalDayUtcRange(DateOnly localDate)
    {
        // DateTimeKind.Local es lo que hace que ToUniversalTime aplique el
        // desfase de la máquina; sin el Kind explícito, .NET asumiría otra cosa.
        var localStart = DateTime.SpecifyKind(localDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local);
        var localEnd = DateTime.SpecifyKind(localDate.ToDateTime(new TimeOnly(23, 59, 59, 999)), DateTimeKind.Local);
        return (localStart.ToUniversalTime(), localEnd.ToUniversalTime());
    }

    public async Task<EvidenceDto> GetAsync(DateOnly localDate, CancellationToken ct = default)
    {
        var (fromUtc, toUtc) = LocalDayUtcRange(localDate);

        var sessions = await _bridge.GetSessionsAsync(fromUtc, toUtc, ct);
        var grades = await _bridge.GetGradesAsync(fromUtc, toUtc, ct);
        var (resolved, open) = await _bridge.GetActionItemsAsync(fromUtc, toUtc, ct);
        var rounds = await _bridge.GetClosedRoundsAsync(fromUtc, toUtc, ct);

        var completed = sessions.Where(s => s.Completed).ToList();

        var perSubject = completed
            .GroupBy(s => (s.SubjectId, s.Subject, s.SubjectType))
            .Select(g =>
            {
                var isWork = g.Key.SubjectType == SubjectType.Work;
                return new EvidenceSubjectDto(
                    g.Key.SubjectId,
                    g.Key.Subject,
                    g.Key.SubjectType.ToDb(),
                    g.Count(),
                    g.Sum(s => s.FocusMinutes),
                    // Solo tienen sentido en Trabajo: en Estudio no se declara
                    // objetivo, así que un 0 ahí sería engañoso.
                    isWork ? g.Count(s => s.Achieved == true) : null,
                    isWork ? g.Select(s => s.Goal).LastOrDefault(o => !string.IsNullOrWhiteSpace(o)) : null);
            })
            .OrderByDescending(m => m.ActualFocusMinutes)
            .ToList();

        return new EvidenceDto(
            localDate,
            completed.Count,
            sessions.Count(s => !s.Completed),
            completed.Sum(s => s.FocusMinutes),
            completed.Sum(s => s.NotesMinutes),
            grades.Values.Sum(),
            grades,
            resolved,
            open,
            rounds,
            perSubject);
    }
}
