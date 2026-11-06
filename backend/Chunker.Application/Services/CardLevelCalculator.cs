namespace Chunker.Application.Services;

/// <summary>
/// Nivel de una tarjeta en el mapa de práctica (D4, flujos-diarios-completos). En el DTO viaja como texto con el
/// nombre del miembro.
/// </summary>
public enum CardLevel { Due, Failed3, Failed2, Failed1, Remembered, Unpracticed, InProgress }

/// <summary>
/// Lo que hace falta saber de una tarjeta para calcular su nivel. <paramref name="IsDue"/> lo calcula quien llama
/// con EL MISMO criterio que la cola <c>reviews/due</c>; <paramref name="HitDatesUtcSinceEdit"/> son los aciertos
/// posteriores a la última edición (o a la creación).
/// </summary>
public record CardLevelInput(bool Approved, bool IsDue, int FailsSinceEdit, IReadOnlyList<DateTime> HitDatesUtcSinceEdit);

/// <summary>
/// CONCEPTO: función pura (sin base de datos ni reloj propio) que decide el nivel de una tarjeta. Los niveles
/// describen lo que PASÓ, no prometen lo que recordarás: el verde ("Remembered") exige aciertos espaciados en días
/// distintos y se pierde con una falla, una edición o cuando la tarjeta vuelve a vencer.
/// </summary>
public static class CardLevelCalculator
{
    public const int MinHits = 3;
    public const int MinDistinctDays = 2;
    public const int MinHoursSinceLastHit = 24;
    public const int PracticeExpiryDays = 30;

    /// <summary>Primera regla que aplique, en este orden (D4).</summary>
    public static CardLevel Compute(CardLevelInput input, DateTime nowUtc, TimeZoneInfo localZone)
    {
        if (input.Approved && input.IsDue) return CardLevel.Due;

        if (input.FailsSinceEdit >= 3) return CardLevel.Failed3;
        if (input.FailsSinceEdit == 2) return CardLevel.Failed2;
        if (input.FailsSinceEdit == 1) return CardLevel.Failed1;

        var hits = input.HitDatesUtcSinceEdit;
        if (hits.Count == 0) return CardLevel.Unpracticed;

        var ultimo = hits.Max();
        // "Días distintos" = día LOCAL de cada acierto (la base guarda UTC).
        var diasDistintos = hits
            .Select(h => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(h, DateTimeKind.Utc), localZone)))
            .Distinct()
            .Count();
        var desdeUltimo = nowUtc - DateTime.SpecifyKind(ultimo, DateTimeKind.Utc);

        var recuerda = hits.Count >= MinHits
            && diasDistintos >= MinDistinctDays
            && desdeUltimo > TimeSpan.FromHours(MinHoursSinceLastHit)
            // En práctica, el verde caduca: sin repasar en 30 días vuelve a "en camino". Una aprobada no caduca
            // por esto (su caducidad es vencer en el repaso, que ya es el nivel Due).
            && (input.Approved || desdeUltimo <= TimeSpan.FromDays(PracticeExpiryDays));

        return recuerda ? CardLevel.Remembered : CardLevel.InProgress;
    }
}
