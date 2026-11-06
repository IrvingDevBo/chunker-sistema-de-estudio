using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Change flujos-diarios-completos, tarea 6.1 (spec practice-card-selection, D4): nivel de cada tarjeta para el mapa
/// de práctica. Función pura; zona fija UTC-6 y "ahora" = miércoles 10:00 local.
/// </summary>
public class CardLevelCalculatorTests
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.CreateCustomTimeZone("UTC-6", TimeSpan.FromHours(-6), "UTC-6", "UTC-6");
    // Miércoles 4 de noviembre de 2026, 10:00 hora local (UTC-6) = 16:00 UTC.
    private static readonly DateTime Ahora = new(2026, 11, 4, 16, 0, 0, DateTimeKind.Utc);

    private static DateTime Local(int dia, int hora, int minuto = 0) =>
        TimeZoneInfo.ConvertTimeToUtc(new DateTime(2026, 11, dia, hora, minuto, 0), Zona);

    private static CardLevel Nivel(bool aprobada, bool vencida, int fallas, params DateTime[] aciertos) =>
        CardLevelCalculator.Compute(new CardLevelInput(aprobada, vencida, fallas, aciertos), Ahora, Zona);

    [Fact]
    public void Tres_Aciertos_En_Dos_Dias_Con_El_Ultimo_Hace_Mas_De_Un_Dia_Es_Remembered()
    {
        // lunes 10:00, lunes 18:00, martes 09:00 (hace 25 h)
        Assert.Equal(CardLevel.Remembered, Nivel(false, false, 0, Local(2, 10), Local(2, 18), Local(3, 9)));
    }

    [Fact]
    public void Los_Mismos_Aciertos_Con_El_Ultimo_Hace_10_Minutos_Es_InProgress()
    {
        Assert.Equal(CardLevel.InProgress,
            Nivel(false, false, 0, Local(2, 10), Local(2, 18), Local(4, 9, 50)));
    }

    [Fact]
    public void Sin_Eventos_Es_Unpracticed()
    {
        Assert.Equal(CardLevel.Unpracticed, Nivel(false, false, 0));
    }

    [Theory]
    [InlineData(1, CardLevel.Failed1)]
    [InlineData(2, CardLevel.Failed2)]
    [InlineData(3, CardLevel.Failed3)]
    [InlineData(4, CardLevel.Failed3)]
    public void Las_Fallas_Desde_La_Edicion_Dan_Su_Nivel(int fallas, CardLevel esperado)
    {
        Assert.Equal(esperado, Nivel(false, false, fallas));
    }

    [Fact]
    public void Aprobada_Y_Vencida_Es_Due_Aunque_Tenga_Fallas()
    {
        Assert.Equal(CardLevel.Due, Nivel(true, true, 3, Local(2, 10)));
    }

    [Fact]
    public void En_Practica_Con_El_Ultimo_Acierto_Hace_31_Dias_Es_InProgress()
    {
        var hace31 = Ahora.AddDays(-31);
        Assert.Equal(CardLevel.InProgress, Nivel(false, false, 0, hace31.AddDays(-2), hace31.AddDays(-1), hace31));
    }

    [Fact]
    public void Aprobada_Con_El_Ultimo_Acierto_Hace_31_Dias_Y_No_Vencida_Es_Remembered()
    {
        var hace31 = Ahora.AddDays(-31);
        Assert.Equal(CardLevel.Remembered, Nivel(true, false, 0, hace31.AddDays(-2), hace31.AddDays(-1), hace31));
    }

    [Fact]
    public void Tres_Aciertos_El_Mismo_Dia_Local_Es_InProgress()
    {
        Assert.Equal(CardLevel.InProgress, Nivel(false, false, 0, Local(2, 8), Local(2, 12), Local(2, 20)));
    }

    [Fact]
    public void Dos_Aciertos_No_Alcanzan_Para_Remembered()
    {
        Assert.Equal(CardLevel.InProgress, Nivel(false, false, 0, Local(2, 10), Local(3, 9)));
    }
}
