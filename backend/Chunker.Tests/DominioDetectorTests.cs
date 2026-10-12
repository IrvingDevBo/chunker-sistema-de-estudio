using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CARACTERIZACIÓN de DominioDetector: documentan lo que el código
/// produce HOY, no una especificación de lo que "debería" producir. Donde el
/// valor sorprende, el comentario "caracteriza:" explica por qué es ese y no
/// otro, sin corregir la implementación.
/// </summary>
public class DominioDetectorTests
{
    // ======================= EsTemaDominado =======================

    [Fact]
    public void EsTemaDominado_Lista_Vacia_Devuelve_False_Y_Tasa_Cero()
    {
        var resultado = DominioDetector.EsTemaDominado(
            new List<int>(), new List<int>(), out var tasa);

        Assert.False(resultado);
        Assert.Equal(0, tasa);
    }

    [Fact]
    public void EsTemaDominado_Alguna_Tarjeta_Con_Menos_De_Minimos_Devuelve_False()
    {
        // una tarjeta con 10 repasos (madura) y otra con solo 2 (no madura):
        // alcanza con que UNA no llegue al mínimo para que el tema no se
        // pueda juzgar, aunque la tasa combinada sería altísima.
        var resultado = DominioDetector.EsTemaDominado(
            new List<int> { 10, 2 }, new List<int> { 10, 2 }, out var tasa);

        Assert.False(resultado);
        Assert.Equal(0, tasa); // caracteriza: al salir por este check, tasa nunca se calcula
    }

    [Fact]
    public void EsTemaDominado_Total_Cero_Devuelve_False()
    {
        // caracteriza: una tarjeta con total=0 ya es "< RepasosMinimos (3)",
        // así que este caso sale por el check de la línea 38
        // (totalPorTarjeta.Any(t => t < RepasosMinimos)), NO por el check de
        // "total == 0" de la línea 41. Dado que RepasosMinimos = 3 > 0, ese
        // segundo check (total == 0) es código inalcanzable en la práctica:
        // para llegar a él con una lista no vacía, todas las tarjetas
        // tendrían que tener total >= 3, y entonces la suma no puede ser 0.
        var resultado = DominioDetector.EsTemaDominado(
            new List<int> { 0 }, new List<int> { 0 }, out var tasa);

        Assert.False(resultado);
        Assert.Equal(0, tasa);
    }

    [Fact]
    public void EsTemaDominado_Tasa_Exactamente_En_El_Borde_090_Devuelve_True()
    {
        // 9/10 = 0.90 exacto; la comparación es >=, así que el borde cuenta.
        var resultado = DominioDetector.EsTemaDominado(
            new List<int> { 10 }, new List<int> { 9 }, out var tasa);

        Assert.True(resultado);
        Assert.Equal(0.90, tasa, 10);
    }

    [Fact]
    public void EsTemaDominado_Tasa_Justo_Por_Debajo_De_090_Devuelve_False()
    {
        // 89/100 = 0.89, justo por debajo del umbral de 0.90.
        var resultado = DominioDetector.EsTemaDominado(
            new List<int> { 100 }, new List<int> { 89 }, out var tasa);

        Assert.False(resultado);
        Assert.Equal(0.89, tasa, 10);
    }

    [Fact]
    public void EsTemaDominado_Varias_Tarjetas_Combinan_Totales_Para_Tasa_Global_Devuelve_True()
    {
        // dos tarjetas, cada una madura (>=3 repasos); la tasa se calcula
        // sobre la SUMA de aciertos y la SUMA de totales, no tarjeta por
        // tarjeta: 18/20 = 0.90.
        var resultado = DominioDetector.EsTemaDominado(
            new List<int> { 10, 10 }, new List<int> { 9, 9 }, out var tasa);

        Assert.True(resultado);
        Assert.Equal(0.90, tasa, 10);
    }

    // ======================= EstaAtascada =======================

    [Fact]
    public void EstaAtascada_Menos_De_Tres_Elementos_Devuelve_False()
    {
        Assert.False(DominioDetector.EstaAtascada(new List<string>()));
        Assert.False(DominioDetector.EstaAtascada(new List<string> { "otraVez" }));
        Assert.False(DominioDetector.EstaAtascada(new List<string> { "otraVez", "dificil" }));
    }

    [Fact]
    public void EstaAtascada_Exactamente_Tres_Todas_OtraVez_Devuelve_True()
    {
        Assert.True(DominioDetector.EstaAtascada(
            new List<string> { "otraVez", "otraVez", "otraVez" }));
    }

    [Fact]
    public void EstaAtascada_Exactamente_Tres_Todas_Dificil_Devuelve_True()
    {
        Assert.True(DominioDetector.EstaAtascada(
            new List<string> { "dificil", "dificil", "dificil" }));
    }

    [Fact]
    public void EstaAtascada_Mezcla_OtraVez_Dificil_En_Las_Tres_Devuelve_True()
    {
        // caracteriza: el código acepta tanto "otraVez" como "dificil" como
        // "fallo"; no exige que las tres sean la misma calificación.
        Assert.True(DominioDetector.EstaAtascada(
            new List<string> { "otraVez", "dificil", "otraVez" }));
    }

    [Fact]
    public void EstaAtascada_Una_Bien_En_El_Prefijo_Devuelve_False()
    {
        Assert.False(DominioDetector.EstaAtascada(
            new List<string> { "bien", "otraVez", "otraVez" }));
    }

    [Fact]
    public void EstaAtascada_Una_Facil_En_El_Prefijo_Devuelve_False()
    {
        Assert.False(DominioDetector.EstaAtascada(
            new List<string> { "otraVez", "facil", "dificil" }));
    }

    [Fact]
    public void EstaAtascada_Una_Bien_En_Tercera_Posicion_Devuelve_False()
    {
        Assert.False(DominioDetector.EstaAtascada(
            new List<string> { "otraVez", "dificil", "bien" }));
    }

    [Fact]
    public void EstaAtascada_Mas_De_Tres_Solo_Mira_El_Prefijo_De_Tres_Devuelve_True()
    {
        // caracteriza: igual que IlusionDetector, Take(Umbral) solo mira las
        // primeras 3 (más reciente primero); lo que venga después no afecta
        // el resultado, aunque sea "bien" o "facil".
        Assert.True(DominioDetector.EstaAtascada(
            new List<string> { "otraVez", "dificil", "otraVez", "bien", "facil" }));
    }

    [Fact]
    public void EstaAtascada_Mas_De_Tres_Con_No_Fallo_En_El_Prefijo_Devuelve_False()
    {
        // la 4ta en adelante sería todo fallo, pero el prefijo de 3 ya tiene
        // un "bien", así que no está atascada.
        Assert.False(DominioDetector.EstaAtascada(
            new List<string> { "otraVez", "bien", "dificil", "otraVez" }));
    }
}
