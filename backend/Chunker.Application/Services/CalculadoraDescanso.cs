namespace Chunker.Application.Services;

/// <summary>
/// FUNCIÓN PURA que calcula cuánto descanso toca tras un bloque de trabajo
/// (Fase 7.4, modo Cronómetro / técnica Flowtime). Misma familia que
/// <see cref="Sm2Scheduler"/>: sin I/O, sin estado, misma entrada → misma salida.
///
/// FUNDAMENTO: en Flowtime el descanso es PROPORCIONAL a lo trabajado, en vez
/// de fijo. Trabajar 90 minutos y descansar 3 no repone; trabajar 15 y descansar
/// 15 rompe el ritmo. La tabla es la del método:
///
///   &lt; 25 min   → 5 min
///   25–50 min  → 8 min
///   50–90 min  → 10 min
///   90+ min    → 15 min
///
/// ⚠️ Esta tabla existe UNA SOLA VEZ en todo el sistema: el frontend NO la
/// duplica, la consulta por API (GET /api/pomodoros/descanso). Duplicarla sería
/// garantizar que un día las dos copias digan cosas distintas.
///
/// El descanso SÍ es cuenta regresiva (a diferencia del foco): es la única fase
/// donde el reloj debe mandar, porque el objetivo es VOLVER.
/// </summary>
public static class CalculadoraDescanso
{
    /// <summary>Minutos de descanso para los minutos trabajados (foco + notas).</summary>
    public static int DescansoMin(int trabajadoMin) => trabajadoMin switch
    {
        < 25 => 5,
        < 50 => 8,
        < 90 => 10,
        _ => 15
    };

    /// <summary>Variante por segundos (lo que mide el frontend). Redondea hacia abajo a minutos.</summary>
    public static int DescansoMinDesdeSegundos(int trabajadoSeg) =>
        DescansoMin(Math.Max(0, trabajadoSeg) / 60);
}
