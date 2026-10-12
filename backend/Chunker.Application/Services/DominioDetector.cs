namespace Chunker.Application.Services;

/// <summary>
/// Señal de "rotación de bancos" (Fase 6.4). Función pura sobre el historial de
/// calificaciones (misma familia que <see cref="IlusionDetector"/>): decide si
/// un TEMA ya te queda chico (dominado) o si una TARJETA se te resiste (atascada).
///
/// FUNDAMENTO PEDAGÓGICO: un banco de preguntas debe ROTAR. Cuando lo dominas,
/// repasarlo es practicar solo lo fácil (ilusión de competencia, ficha 6): toca
/// pedir un set más difícil. Cuando una tarjeta se atasca, repetirla igual no
/// ayuda: hay que reescribirla más clara (Feynman, ficha 12).
/// El sistema solo SUGIERE; nunca borra ni rota nada por su cuenta.
/// </summary>
public static class DominioDetector
{
    /// <summary>Repasos mínimos por tarjeta para considerar un tema "maduro".</summary>
    public const int RepasosMinimos = 3;

    /// <summary>Tasa de aciertos (bien/fácil) a partir de la cual el tema está "dominado".</summary>
    public const double TasaDominio = 0.90;

    /// <summary>
    /// ¿El tema está dominado? Requiere que TODAS sus tarjetas tengan ≥3 repasos
    /// y que la tasa global de aciertos del tema sea ≥90%.
    /// </summary>
    /// <param name="totalPorTarjeta">Total de repasos de cada tarjeta del tema.</param>
    /// <param name="aciertosPorTarjeta">Aciertos (bien/fácil) de cada tarjeta, en el mismo orden.</param>
    /// <param name="tasa">Devuelve la tasa calculada (0..1), útil para mostrarla.</param>
    public static bool EsTemaDominado(
        IReadOnlyList<int> totalPorTarjeta,
        IReadOnlyList<int> aciertosPorTarjeta,
        out double tasa)
    {
        tasa = 0;
        // Un tema sin tarjetas, o con alguna tarjeta con poco historial, aún no
        // se puede juzgar dominado.
        if (totalPorTarjeta.Count == 0) return false;
        if (totalPorTarjeta.Any(t => t < RepasosMinimos)) return false;

        var total = totalPorTarjeta.Sum();
        if (total == 0) return false;

        var aciertos = aciertosPorTarjeta.Sum();
        tasa = (double)aciertos / total;
        return tasa >= TasaDominio;
    }

    /// <summary>
    /// ¿La tarjeta está atascada? Sus últimos 3 repasos fueron todos fallo
    /// ("otraVez"/"dificil"). Misma ventana (3) que el detector de ilusión.
    /// </summary>
    /// <param name="calificacionesRecientes">Más reciente primero.</param>
    public static bool EstaAtascada(IReadOnlyList<string> calificacionesRecientes)
    {
        if (calificacionesRecientes.Count < IlusionDetector.Umbral) return false;
        return calificacionesRecientes
            .Take(IlusionDetector.Umbral)
            .All(c => c is "otraVez" or "dificil");
    }
}
