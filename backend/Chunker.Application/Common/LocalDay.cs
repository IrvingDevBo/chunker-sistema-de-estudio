namespace Chunker.Application.Common;

/// <summary>
/// Día LOCAL del usuario, traducido a UTC (G3). La base guarda instantes en UTC,
/// pero "hoy" y "esta semana" son el día natural de la persona: un pomodoro a las
/// 20:00 locales en UTC-4 es ya el día siguiente en UTC.
///
/// Por defecto usa la zona de la máquina (TimeZoneInfo.Local). La zona se puede
/// pasar explícita para verificar sin depender del servidor.
/// </summary>
public static class LocalDay
{
    /// <summary>
    /// Bordes de un día local completo en instantes UTC. El cierre es 23:59:59.999
    /// (no la medianoche siguiente), igual que la versión anterior de EvidenceService.
    /// </summary>
    public static (DateTime FromUtc, DateTime ToUtc) UtcRange(DateOnly localDate, TimeZoneInfo? zone = null)
    {
        var zona = zone ?? TimeZoneInfo.Local;
        var inicioLocal = localDate.ToDateTime(TimeOnly.MinValue);
        var finLocal = localDate.ToDateTime(new TimeOnly(23, 59, 59, 999));
        return (
            TimeZoneInfo.ConvertTimeToUtc(inicioLocal, zona),
            TimeZoneInfo.ConvertTimeToUtc(finLocal, zona));
    }

    /// <summary>Qué día local es ese instante UTC para el usuario.</summary>
    public static DateOnly Today(DateTime nowUtc, TimeZoneInfo? zone = null)
    {
        var zona = zone ?? TimeZoneInfo.Local;
        var utc = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, zona));
    }
}
