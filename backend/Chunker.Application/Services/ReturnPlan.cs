using Chunker.Application.Interfaces;

namespace Chunker.Application.Services;

/// <summary>
/// Regreso escalonado al retomar una materia (B1, spec subject-pause, design D10). Función PURA: no toca
/// BD ni el reloj. El tope diario es una constante (20); reparte las vencidas en días y, cada día, entrega
/// las de MÁS riesgo primero (mayor atraso en proporción a su intervalo — la misma medida que la urgencia).
/// </summary>
public static class ReturnPlan
{
    /// <summary>Tope diario del regreso. Constante, no ajuste (design D10): se puede volver configurable después.</summary>
    public const int DailyCap = 20;

    /// <summary>Las vencidas caben en el tope: la materia vuelve directo a ACTIVA, sin plan de regreso.</summary>
    public static bool FitsInCap(int overdueCount) => overdueCount <= DailyCap;

    /// <summary>Plan como se muestra ("3 días, ~20 por día"): días = ⌈vencidas / tope⌉.</summary>
    public static (int Days, int PerDay) Summarize(int overdueCount)
    {
        var days = overdueCount <= 0 ? 0 : (int)Math.Ceiling(overdueCount / (double)DailyCap);
        return (days, DailyCap);
    }

    /// <summary>
    /// Ordena las vencidas por RIESGO (atraso relativo a su intervalo), de mayor a menor. El atraso se
    /// mide contra <paramref name="referencia"/>; el intervalo tiene piso 1 para no dividir por cero.
    /// </summary>
    public static List<CardUrgencyInput> OrderByRisk(IEnumerable<CardUrgencyInput> overdue, DateTime referencia) =>
        overdue
            .OrderByDescending(c => (referencia - c.NextReview).TotalDays / Math.Max(1, c.Interval))
            .ToList();

    /// <summary>
    /// La tanda que entra a la cola. La cuota del día es <c>tope − repasadas hoy</c>. Con
    /// <paramref name="continueReturn"/> se entrega la tanda SIGUIENTE (las de mañana), en el mismo orden.
    /// </summary>
    public static List<CardUrgencyInput> TakeForToday(
        IReadOnlyList<CardUrgencyInput> orderedOverdue, int reviewedToday, bool continueReturn = false)
    {
        var quota = Math.Max(0, DailyCap - reviewedToday);
        return continueReturn
            ? orderedOverdue.Skip(quota).Take(DailyCap).ToList()
            : orderedOverdue.Take(quota).ToList();
    }
}
