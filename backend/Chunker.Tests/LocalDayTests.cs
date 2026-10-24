using Chunker.Application.Common;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Día LOCAL del usuario (G3, spec study-stats). La zona se simula con UTC-4
/// (Bolivia) para que el test sea igual en cualquier máquina: no depende de la
/// zona del servidor donde corre el CI.
/// </summary>
public class LocalDayTests
{
    private static readonly TimeZoneInfo UtcMenos4 =
        TimeZoneInfo.CreateCustomTimeZone("UTC-4", TimeSpan.FromHours(-4), "UTC-4", "UTC-4");

    [Fact]
    public void UtcRange_del_dia_local_en_UTC_menos_4_empieza_a_las_04_UTC()
    {
        // 00:00 locales del 15 = 04:00 UTC del 15.
        var (desde, _) = LocalDay.UtcRange(new DateOnly(2026, 3, 15), UtcMenos4);

        Assert.Equal(new DateTime(2026, 3, 15, 4, 0, 0, DateTimeKind.Utc), desde);
    }

    [Fact]
    public void UtcRange_del_dia_local_en_UTC_menos_4_termina_a_las_03_59_UTC_del_dia_siguiente()
    {
        // 23:59:59.999 locales del 15 = 03:59:59.999 UTC del 16.
        var (_, hasta) = LocalDay.UtcRange(new DateOnly(2026, 3, 15), UtcMenos4);

        Assert.Equal(new DateTime(2026, 3, 16, 3, 59, 59, 999, DateTimeKind.Utc), hasta);
    }

    [Fact]
    public void Pomodoro_a_las_20_locales_cae_en_el_dia_local_aunque_en_UTC_ya_sea_el_dia_siguiente()
    {
        // Escenario de la spec: 20:00 locales del 15 = 00:00 UTC del 16.
        var completadoUtc = new DateTime(2026, 3, 16, 0, 0, 0, DateTimeKind.Utc);

        var (desde, hasta) = LocalDay.UtcRange(new DateOnly(2026, 3, 15), UtcMenos4);

        Assert.InRange(completadoUtc, desde, hasta);
    }

    [Fact]
    public void Today_a_las_00_30_UTC_sigue_siendo_el_dia_anterior_en_UTC_menos_4()
    {
        var ahoraUtc = new DateTime(2026, 3, 16, 0, 30, 0, DateTimeKind.Utc);

        var hoy = LocalDay.Today(ahoraUtc, UtcMenos4);

        Assert.Equal(new DateOnly(2026, 3, 15), hoy);
    }

    [Fact]
    public void Today_a_las_04_UTC_ya_es_el_dia_nuevo_en_UTC_menos_4()
    {
        var ahoraUtc = new DateTime(2026, 3, 16, 4, 0, 0, DateTimeKind.Utc);

        var hoy = LocalDay.Today(ahoraUtc, UtcMenos4);

        Assert.Equal(new DateOnly(2026, 3, 16), hoy);
    }
}
