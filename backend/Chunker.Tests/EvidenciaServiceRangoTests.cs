using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CARACTERIZACIÓN de EvidenciaService.RangoUtcDelDiaLocal: documentan
/// lo que el código produce HOY, no una especificación de lo que "debería"
/// producir.
///
/// ⚠️ Este método depende de la zona horaria de la máquina (usa
/// DateTimeKind.Local + ToUniversalTime()). Por eso NINGÚN assert acá compara
/// contra un literal UTC absoluto: todo se verifica por invariantes o
/// recalculando, dentro del propio test, la misma conversión que hace el
/// código bajo prueba. Así el test es verde sin importar en qué TZ corra el CI.
///
/// Fuera de alcance: la parte async de EvidenciaService (pide
/// IPuenteRepository) no se toca ni se instancia.
/// </summary>
public class EvidenciaServiceRangoTests
{
    public static IEnumerable<object[]> Fechas =>
        new List<object[]>
        {
            new object[] { new DateOnly(2026, 3, 15) },
            // fecha elegida por si la máquina de CI corriera en una TZ con DST
            // relevante alrededor de esas fechas; Bolivia no tiene DST, pero el
            // invariante debe sostenerse igual en cualquier TZ.
            new object[] { new DateOnly(2026, 11, 1) },
        };

    [Theory]
    [MemberData(nameof(Fechas))]
    public void DesdeUtc_Y_HastaUtc_Tienen_Kind_Utc(DateOnly fechaLocal)
    {
        var (desdeUtc, hastaUtc) = EvidenciaService.RangoUtcDelDiaLocal(fechaLocal);

        Assert.Equal(DateTimeKind.Utc, desdeUtc.Kind);
        Assert.Equal(DateTimeKind.Utc, hastaUtc.Kind);
    }

    [Theory]
    [MemberData(nameof(Fechas))]
    public void DesdeUtc_Es_Menor_Que_HastaUtc(DateOnly fechaLocal)
    {
        var (desdeUtc, hastaUtc) = EvidenciaService.RangoUtcDelDiaLocal(fechaLocal);

        Assert.True(desdeUtc < hastaUtc);
    }

    [Theory]
    [MemberData(nameof(Fechas))]
    public void El_Span_Entre_HastaUtc_Y_DesdeUtc_Es_23_59_59_999_No_24Hs_Exactas(DateOnly fechaLocal)
    {
        var (desdeUtc, hastaUtc) = EvidenciaService.RangoUtcDelDiaLocal(fechaLocal);

        var span = hastaUtc - desdeUtc;

        // caracteriza: el rango cubre el día local hasta 23:59:59.999, no hasta
        // la medianoche del día siguiente, por lo que el span es un milisegundo
        // menos que 24 horas. Ambos extremos sufren el mismo offset de TZ, así
        // que el span es invariante a la zona horaria de la máquina.
        Assert.Equal(new TimeSpan(0, 23, 59, 59, 999), span);
    }

    [Theory]
    [MemberData(nameof(Fechas))]
    public void DesdeUtc_Coincide_Con_Recalcular_La_Misma_Conversion_En_El_Test(DateOnly fechaLocal)
    {
        var (desdeUtc, _) = EvidenciaService.RangoUtcDelDiaLocal(fechaLocal);

        var esperado = DateTime.SpecifyKind(fechaLocal.ToDateTime(TimeOnly.MinValue), DateTimeKind.Local)
            .ToUniversalTime();

        Assert.Equal(esperado, desdeUtc);
    }

    [Theory]
    [MemberData(nameof(Fechas))]
    public void HastaUtc_Coincide_Con_Recalcular_La_Misma_Conversion_En_El_Test(DateOnly fechaLocal)
    {
        var (_, hastaUtc) = EvidenciaService.RangoUtcDelDiaLocal(fechaLocal);

        var esperado = DateTime.SpecifyKind(fechaLocal.ToDateTime(new TimeOnly(23, 59, 59, 999)), DateTimeKind.Local)
            .ToUniversalTime();

        Assert.Equal(esperado, hastaUtc);
    }
}
