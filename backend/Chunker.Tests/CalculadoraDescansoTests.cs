using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CARACTERIZACIÓN de CalculadoraDescanso: documentan lo que el
/// código produce HOY, no una especificación de lo que "debería" producir.
/// Donde el valor sorprende, el comentario "caracteriza:" explica por qué es
/// ese y no otro, sin corregir la implementación.
/// </summary>
public class CalculadoraDescansoTests
{
    // ---------- DescansoMin: tabla de tramos y sus bordes exactos ----------

    [Theory]
    [InlineData(0, 5)]
    [InlineData(24, 5)] // borde alto del tramo < 25
    [InlineData(25, 8)] // borde bajo del tramo 25-50
    [InlineData(49, 8)] // borde alto del tramo 25-50
    [InlineData(50, 10)] // borde bajo del tramo 50-90
    [InlineData(89, 10)] // borde alto del tramo 50-90
    [InlineData(90, 15)] // borde bajo del tramo 90+
    [InlineData(200, 15)]
    public void DescansoMin_Respeta_Los_Tramos_Y_Sus_Bordes(int trabajadoMin, int esperadoMin)
    {
        Assert.Equal(esperadoMin, CalculadoraDescanso.DescansoMin(trabajadoMin));
    }

    // ---------- DescansoMinDesdeSegundos: floor a minutos ----------

    [Theory]
    [InlineData(0, 5)]
    [InlineData(1499, 5)] // 1499s / 60 = 24 (floor) -> tramo < 25 -> 5
    [InlineData(1500, 8)] // 1500s / 60 = 25 (exacto) -> tramo 25-50 -> 8
    // caracteriza: un negativo no es un caso de error, se trata como 0
    // (Math.Max(0, trabajadoSeg)) y cae en el tramo más bajo.
    [InlineData(-10, 5)]
    public void DescansoMinDesdeSegundos_Redondea_Hacia_Abajo_Y_Trata_Negativos_Como_Cero(
        int trabajadoSeg, int esperadoMin)
    {
        Assert.Equal(esperadoMin, CalculadoraDescanso.DescansoMinDesdeSegundos(trabajadoSeg));
    }
}
