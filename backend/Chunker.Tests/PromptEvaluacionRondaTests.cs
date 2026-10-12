using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CARACTERIZACIÓN de PromptEvaluacionRonda: documentan el texto que
/// `Componer` produce HOY, no una especificación de lo que "debería" producir.
/// Comparamos por fragmentos (Assert.Contains) sobre líneas normalizadas, no el
/// bloque entero como literal gigante.
/// </summary>
public class PromptEvaluacionRondaTests
{
    private static string Normalizar(string texto) => texto.Replace("\r\n", "\n");

    [Fact]
    public void Componer_Con_Temas_Interpola_La_Lista_Separada_Por_Coma_Y_Espacio()
    {
        var resultado = Normalizar(PromptEvaluacionRonda.Componer(new List<string> { "C#", "SQL" }));

        Assert.Contains("Estoy practicando **C#, SQL**, apuntando a un nivel", resultado);
    }

    [Fact]
    public void Componer_Con_Lista_Vacia_Usa_El_Fallback_Literal()
    {
        var resultado = Normalizar(PromptEvaluacionRonda.Componer(new List<string>()));

        Assert.Contains("Estoy practicando **[escribe aquí los temas]**, apuntando a un nivel", resultado);
    }

    [Fact]
    public void Componer_Incluye_El_Marcador_De_Nivel_Ajustable()
    {
        var resultado = Normalizar(PromptEvaluacionRonda.Componer(new List<string> { "Álgebra" }));

        Assert.Contains("[ajusta: junior / semi-senior / senior]", resultado);
    }

    [Fact]
    public void Componer_Incluye_Las_Secciones_Fijas()
    {
        var resultado = Normalizar(PromptEvaluacionRonda.Componer(new List<string> { "Álgebra" }));

        Assert.Contains("## Qué necesito de ti", resultado);
        Assert.Contains("## Cómo leer las marcas", resultado);
    }

    [Fact]
    public void Componer_Incluye_El_Formato_Pedido_Para_Preguntas_Nuevas()
    {
        var resultado = Normalizar(PromptEvaluacionRonda.Componer(new List<string> { "Álgebra" }));

        Assert.Contains("`pregunta --- respuesta ===`", resultado);
    }

    [Fact]
    public void Componer_Termina_En_Separador_Antes_Del_Contenido_De_La_Ronda()
    {
        var resultado = Normalizar(PromptEvaluacionRonda.Componer(new List<string> { "Álgebra" }));

        // caracteriza: el StringBuilder usa AppendLine, así que el bloque termina
        // en "---" seguido de un salto de línea final (no "---" pelado al final).
        Assert.EndsWith("---\n", resultado);
    }
}
