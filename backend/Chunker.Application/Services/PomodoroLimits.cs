namespace Chunker.Application.Services;

/// <summary>
/// CONCEPTO: constante única del límite de pausa (tarea 3.3/3.4, design.md D3).
/// Al reanudar un ciclo pausado, si pasó más tiempo que este límite desde que
/// se pausó, el ciclo NO vuelve a EnCurso: pasa a PendienteDeCierre (tarea
/// 3.5/3.6 reutiliza esta misma constante, así nunca hay dos números distintos
/// diciendo cuánto dura la pausa permitida).
///
/// POR QUÉ (LHTL): el límite es el anti-"snooze infinito" — mantiene vivo el
/// compromiso del bloque. Pausar es legítimo, pero pausar sin límite sería
/// indistinguible de abandonar el ciclo sin decirlo.
/// </summary>
public static class PomodoroLimits
{
    /// <summary>Minutos máximos que un ciclo puede estar Pausado antes de pasar a PendienteDeCierre al reanudar.</summary>
    public const int PauseLimitMinutes = 10;
}
