using Chunker.Application.DTOs.Puente;
using Chunker.Application.Interfaces;

namespace Chunker.Application.Services;

/// <summary>Cuánto cuesta de verdad una tarjeta, derivado del historial (Fase 10.4).</summary>
public interface IVelocidadRepasoService
{
    Task<VelocidadRepasoDto> CalcularAsync(CancellationToken ct = default);
}

/// <summary>
/// Deriva los segundos que cuesta una tarjeta a partir de `ReviewLog`, en vez
/// de inventar una constante.
///
/// LA IDEA: Chunker nunca cronometró una tarjeta suelta — mide por sesión. Pero
/// cada vez que se pulsa un botón de calificación se escribe una fila con su
/// hora, así que la diferencia entre dos calificaciones consecutivas *es* lo que
/// costó esa tarjeta. No hay que medir nada nuevo: hay que restar.
///
///   21:03:12  tarjeta A
///   21:03:41  tarjeta B   → 29 s
///   21:04:05  tarjeta C   → 24 s
///
/// Función esencialmente PURA (la parte de cálculo está separada de la consulta
/// para poder verificarla con datos sembrados). No se persiste nada: es un
/// derivado, y lo derivable no se almacena — misma política que la señal de
/// ilusión de competencia.
/// </summary>
public class VelocidadRepasoService : IVelocidadRepasoService
{
    /// <summary>Cuántas calificaciones recientes se miran. Suficiente para una mediana estable.</summary>
    public const int MuestrasAMirar = 200;

    /// <summary>Hueco máximo que cuenta como "tarjeta". Más que esto = te levantaste.</summary>
    public const int HuecoMaximoSeg = 300;

    /// <summary>Diferencia mínima creíble: por debajo es doble clic o rebote.</summary>
    public const int HuecoMinimoSeg = 2;

    /// <summary>Con menos muestras válidas que esto, el dato no es fiable.</summary>
    public const int MinimoMuestras = 20;

    /// <summary>Valor genérico declarado, cuando aún no hay historial suficiente.</summary>
    public const int RespaldoSegundos = 30;

    private readonly IPuenteRepository _puente;

    public VelocidadRepasoService(IPuenteRepository puente) => _puente = puente;

    public async Task<VelocidadRepasoDto> CalcularAsync(CancellationToken ct = default)
    {
        var fechas = await _puente.GetFechasReviewLogAsync(MuestrasAMirar, ct);
        return Calcular(fechas);
    }

    /// <summary>
    /// El cálculo puro: recibe las fechas ya ordenadas ascendentemente y
    /// devuelve la mediana de los intervalos creíbles.
    /// </summary>
    public static VelocidadRepasoDto Calcular(IReadOnlyList<DateTime> fechasAscendentes)
    {
        var intervalos = new List<double>();
        for (int i = 1; i < fechasAscendentes.Count; i++)
        {
            var seg = (fechasAscendentes[i] - fechasAscendentes[i - 1]).TotalSeconds;
            // Fuera los huecos largos (dejaste la pantalla abierta) y los
            // absurdamente cortos (rebote de clic). La PRIMERA fila de cada
            // tanda no tiene anterior real: cae aquí por el hueco largo.
            if (seg >= HuecoMinimoSeg && seg <= HuecoMaximoSeg)
                intervalos.Add(seg);
        }

        if (intervalos.Count < MinimoMuestras)
            return new VelocidadRepasoDto(RespaldoSegundos, intervalos.Count, "respaldo");

        // MEDIANA, no promedio: si una muestra rara se cuela pese a los filtros,
        // la mediana no se deja arrastrar por ella.
        intervalos.Sort();
        var medio = intervalos.Count / 2;
        var mediana = intervalos.Count % 2 == 1
            ? intervalos[medio]
            : (intervalos[medio - 1] + intervalos[medio]) / 2;

        return new VelocidadRepasoDto((int)Math.Round(mediana), intervalos.Count, "derivado");
    }
}
