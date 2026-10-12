using Chunker.Application.DTOs.Puente;
using Chunker.Application.Interfaces;
using Chunker.Domain.Entities;

namespace Chunker.Application.Services;

/// <summary>Qué pasó realmente un día (Fase 10.2).</summary>
public interface IEvidenciaService
{
    Task<EvidenciaDto> GetAsync(DateOnly fechaLocal, CancellationToken ct = default);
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
public class EvidenciaService : IEvidenciaService
{
    private readonly IPuenteRepository _puente;

    public EvidenciaService(IPuenteRepository puente) => _puente = puente;

    /// <summary>
    /// Convierte un día local completo al rango de instantes UTC equivalente.
    /// Público y estático para poder verificarlo aparte.
    /// </summary>
    public static (DateTime DesdeUtc, DateTime HastaUtc) RangoUtcDelDiaLocal(DateOnly fechaLocal)
    {
        // DateTimeKind.Local es lo que hace que ToUniversalTime aplique el
        // desfase de la máquina; sin el Kind explícito, .NET asumiría otra cosa.
        var inicioLocal = DateTime.SpecifyKind(fechaLocal.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local);
        var finLocal = DateTime.SpecifyKind(fechaLocal.ToDateTime(new TimeOnly(23, 59, 59, 999)), DateTimeKind.Local);
        return (inicioLocal.ToUniversalTime(), finLocal.ToUniversalTime());
    }

    public async Task<EvidenciaDto> GetAsync(DateOnly fechaLocal, CancellationToken ct = default)
    {
        var (desdeUtc, hastaUtc) = RangoUtcDelDiaLocal(fechaLocal);

        var sesiones = await _puente.GetSesionesAsync(desdeUtc, hastaUtc, ct);
        var calificaciones = await _puente.GetCalificacionesAsync(desdeUtc, hastaUtc, ct);
        var (resueltos, abiertos) = await _puente.GetPendientesAsync(desdeUtc, hastaUtc, ct);
        var rondas = await _puente.GetRondasCerradasAsync(desdeUtc, hastaUtc, ct);

        var completadas = sesiones.Where(s => s.Completada).ToList();

        var porMateria = completadas
            .GroupBy(s => (s.SubjectId, s.Materia, s.TipoMateria))
            .Select(g =>
            {
                var esTrabajo = g.Key.TipoMateria == TipoMateria.Trabajo;
                return new EvidenciaMateriaDto(
                    g.Key.SubjectId,
                    g.Key.Materia,
                    g.Key.TipoMateria.ToString(),
                    g.Count(),
                    g.Sum(s => s.MinutosFoco),
                    // Solo tienen sentido en Trabajo: en Estudio no se declara
                    // objetivo, así que un 0 ahí sería engañoso.
                    esTrabajo ? g.Count(s => s.Logrado == true) : null,
                    esTrabajo ? g.Select(s => s.Objetivo).LastOrDefault(o => !string.IsNullOrWhiteSpace(o)) : null);
            })
            .OrderByDescending(m => m.MinutosFocoReal)
            .ToList();

        return new EvidenciaDto(
            fechaLocal,
            completadas.Count,
            sesiones.Count(s => !s.Completada),
            completadas.Sum(s => s.MinutosFoco),
            completadas.Sum(s => s.MinutosNotas),
            calificaciones.Values.Sum(),
            calificaciones,
            resueltos,
            abiertos,
            rondas,
            porMateria);
    }
}
