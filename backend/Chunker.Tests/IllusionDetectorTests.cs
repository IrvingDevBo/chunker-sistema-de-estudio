using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CARACTERIZACIÓN de IllusionDetector: documentan lo que el código
/// produce HOY, no una especificación de lo que "debería" producir. Donde el
/// valor sorprende, el comentario "caracteriza:" explica por qué es ese y no
/// otro, sin corregir la implementación.
/// </summary>
public class IllusionDetectorTests
{
    // ---------- Menos que Umbral (3) ----------

    [Fact]
    public void IsIllusion_Lista_Vacia_Devuelve_False()
    {
        Assert.False(IllusionDetector.IsIllusion(new List<string>()));
    }

    [Fact]
    public void IsIllusion_Un_Elemento_Devuelve_False()
    {
        Assert.False(IllusionDetector.IsIllusion(new List<string> { "facil" }));
    }

    [Fact]
    public void IsIllusion_Dos_Elementos_Devuelve_False()
    {
        // incluso si ambos son "facil", no llega al Umbral de 3
        Assert.False(IllusionDetector.IsIllusion(new List<string> { "facil", "facil" }));
    }

    // ---------- Exactamente Umbral, todas "facil" ----------

    [Fact]
    public void IsIllusion_Exactamente_Tres_Facil_Devuelve_True()
    {
        Assert.True(IllusionDetector.IsIllusion(new List<string> { "facil", "facil", "facil" }));
    }

    // ---------- Más de Umbral: solo mira el prefijo de 3 ----------

    [Fact]
    public void IsIllusion_Mas_De_Tres_Con_Las_Primeras_Tres_Facil_Devuelve_True()
    {
        // caracteriza: Take(Umbral) solo mira las primeras 3 (más reciente
        // primero); lo que venga después (aquí "bien", un no-"facil") no
        // afecta el resultado.
        Assert.True(IllusionDetector.IsIllusion(new List<string> { "facil", "facil", "facil", "bien" }));
    }

    [Fact]
    public void IsIllusion_Cuarta_Posicion_No_Facil_No_Importa_Devuelve_True()
    {
        // caracteriza: igual que el caso anterior, remarcando que la 4ta (y
        // más allá) nunca entra en la evaluación aunque sea "otraVez".
        Assert.True(IllusionDetector.IsIllusion(new List<string> { "facil", "facil", "facil", "otraVez", "otraVez" }));
    }

    // ---------- Una no-"facil" en cualquier posición del prefijo ----------

    [Fact]
    public void IsIllusion_No_Facil_En_Primera_Posicion_Devuelve_False()
    {
        Assert.False(IllusionDetector.IsIllusion(new List<string> { "bien", "facil", "facil" }));
    }

    [Fact]
    public void IsIllusion_No_Facil_En_Segunda_Posicion_Devuelve_False()
    {
        Assert.False(IllusionDetector.IsIllusion(new List<string> { "facil", "dificil", "facil" }));
    }

    [Fact]
    public void IsIllusion_No_Facil_En_Tercera_Posicion_Devuelve_False()
    {
        Assert.False(IllusionDetector.IsIllusion(new List<string> { "facil", "facil", "otraVez" }));
    }

    [Fact]
    public void IsIllusion_No_Facil_En_Tercera_Posicion_Con_Mas_Elementos_Despues_Devuelve_False()
    {
        // la 4ta en adelante sería "facil", pero el prefijo de 3 ya tiene un
        // "otraVez" en la posición 3, así que no es ilusión.
        Assert.False(IllusionDetector.IsIllusion(new List<string> { "facil", "facil", "otraVez", "facil" }));
    }
}
