using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Change flujos-diarios-completos, tarea 8.1 (spec ai-tutor-review, D11): el prompt de evaluación de la ronda sigue
/// el protocolo de tutor. La IA explica y verifica; las respuestas las escribe el usuario.
/// </summary>
public class RoundEvaluationPromptTutorTests
{
    private static string Prompt() =>
        RoundEvaluationPrompt.Compose(new List<string> { "Álgebra" }).Replace("\r\n", "\n");

    [Theory]
    [InlineData("no escribas la respuesta")]           // 2: sin escribir la respuesta correcta completa
    [InlineData("solo el texto de la pregunta")]       // 5: preguntas nuevas sin respuesta
    [InlineData("si no estás segura")]                  // 6: declarar la incertidumbre
    [InlineData("con mis palabras")]                    // 7: el bloque final usa MIS respuestas
    public void Contiene_Las_Frases_Clave_Del_Protocolo_De_Tutor(string frase)
    {
        Assert.Contains(frase, Prompt(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Pide_Reescribir_Las_Falladas_Y_Verificar_Cada_Version()
    {
        var p = Prompt();
        Assert.Contains("reescriba", p, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("verifica cada versión", p, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Pide_Partir_Las_Preguntas_Largas_Y_Que_El_Usuario_Escriba_Las_Dos()
    {
        Assert.Contains("partirla", Prompt(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Ya_No_Pide_Nota_Conteo_Ni_Preguntas_Nuevas_Con_Respuesta()
    {
        var p = Prompt();
        Assert.DoesNotContain("nota de 1 a 5", p, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Conteo final", p, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Preguntas nuevas** (3–5)", p, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Preguntas nuevas (3–5)", p, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Conserva_Las_Marcas_Y_La_Regla_De_No_Penalizar_Respuestas_Vacias()
    {
        var p = Prompt();
        Assert.Contains("## Cómo leer las marcas", p);
        Assert.Contains("(sin responder)", p);
        Assert.Contains("no la penalices", p, StringComparison.OrdinalIgnoreCase);
    }
}
