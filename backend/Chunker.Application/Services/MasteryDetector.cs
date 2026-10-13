namespace Chunker.Application.Services;

/// <summary>
/// Señal de "rotación de bancos" (Fase 6.4). Función pura sobre el historial de
/// calificaciones (misma familia que <see cref="IllusionDetector"/>): decide si
/// un TEMA ya te queda chico (dominado) o si una TARJETA se te resiste (atascada).
///
/// FUNDAMENTO PEDAGÓGICO: un banco de preguntas debe ROTAR. Cuando lo dominas,
/// repasarlo es practicar solo lo fácil (ilusión de competencia, ficha 6): toca
/// pedir un set más difícil. Cuando una tarjeta se atasca, repetirla igual no
/// ayuda: hay que reescribirla más clara (Feynman, ficha 12).
/// El sistema solo SUGIERE; nunca borra ni rota nada por su cuenta.
/// </summary>
public static class MasteryDetector
{
    /// <summary>Repasos mínimos por tarjeta para considerar un tema "maduro".</summary>
    public const int MinReviews = 3;

    /// <summary>Tasa de aciertos (bien/fácil) a partir de la cual el tema está "dominado".</summary>
    public const double MasteryRate = 0.90;

    /// <summary>
    /// ¿El tema está dominado? Requiere que TODAS sus tarjetas tengan ≥3 repasos
    /// y que la tasa global de aciertos del tema sea ≥90%.
    /// </summary>
    /// <param name="totalPerCard">Total de repasos de cada tarjeta del tema.</param>
    /// <param name="hitsPerCard">Aciertos (bien/fácil) de cada tarjeta, en el mismo orden.</param>
    /// <param name="rate">Devuelve la tasa calculada (0..1), útil para mostrarla.</param>
    public static bool IsTopicMastered(
        IReadOnlyList<int> totalPerCard,
        IReadOnlyList<int> hitsPerCard,
        out double rate)
    {
        rate = 0;
        // Un tema sin tarjetas, o con alguna tarjeta con poco historial, aún no
        // se puede juzgar dominado.
        if (totalPerCard.Count == 0) return false;
        if (totalPerCard.Any(t => t < MinReviews)) return false;

        var total = totalPerCard.Sum();
        if (total == 0) return false;

        var hits = hitsPerCard.Sum();
        rate = (double)hits / total;
        return rate >= MasteryRate;
    }

    /// <summary>
    /// ¿La tarjeta está atascada? Sus últimos 3 repasos fueron todos fallo
    /// ("otraVez"/"dificil"). Misma ventana (3) que el detector de ilusión.
    /// </summary>
    /// <param name="recentGrades">Más reciente primero.</param>
    public static bool IsStuck(IReadOnlyList<string> recentGrades)
    {
        if (recentGrades.Count < IllusionDetector.Threshold) return false;
        return recentGrades
            .Take(IllusionDetector.Threshold)
            .All(c => c is "otraVez" or "dificil");
    }
}
