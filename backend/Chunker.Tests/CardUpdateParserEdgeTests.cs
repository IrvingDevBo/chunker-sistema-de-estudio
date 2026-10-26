using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 12.1 (pasada de casos borde sobre el grupo 5): refuerza <see cref="CardUpdateParser"/> en
/// entradas adversariales que el pegado real produce — marcador en MAYÚSCULAS (los LLM los escriben así),
/// exceso de separadores, y saltos de línea CRLF del portapapeles de Windows. Función pura: sin BD ni HTTP.
/// </summary>
public class CardUpdateParserEdgeTests
{
    [Fact]
    public void Marcador_En_Mayusculas_Se_Normaliza_A_Minusculas()
    {
        // POR QUÉ: la búsqueda global compara contra Card.Marker (hex en minúscula). Si el pegado trae
        // mayúsculas (frecuente desde un LLM), tiene que casar igual, no crear un duplicado.
        var texto = "^ABC12345\n¿Qué es un índice?\n---\nUna estructura que acelera la búsqueda.";

        var tarjeta = Assert.Single(CardUpdateParser.Parse(texto).Cards);

        Assert.Equal("abc12345", tarjeta.Marker);
    }

    [Fact]
    public void Nueva_De_En_Mayusculas_Se_Normaliza_A_Minusculas()
    {
        var texto = "^nueva-de ABC12345\n¿Y los compuestos?\n---\nCubren varias columnas.";

        var tarjeta = Assert.Single(CardUpdateParser.Parse(texto).Cards);

        Assert.Equal("abc12345", tarjeta.NewFromMarker);
    }

    [Fact]
    public void Demasiados_Separadores_Son_Error_Con_Su_Numero()
    {
        // Pregunta, respuesta, metáfora y un cuarto segmento de más: no se puede adivinar qué es.
        var texto = "P\n---\nR\n---\nMetáfora\n---\nsobra esto";

        var r = CardUpdateParser.Parse(texto);

        Assert.Empty(r.Cards);
        var error = Assert.Single(r.Errors);
        Assert.Contains("1", error);
    }

    [Fact]
    public void Entrada_Con_CRLF_Del_Portapapeles_Se_Parsea_Igual()
    {
        // El portapapeles de Windows entrega \r\n. El bloque, el metadato y los segmentos tienen que salir
        // limpios, sin un \r pegado a la pregunta o al marcador.
        var texto = "^ABC12345\r\n¿Pregunta?\r\n---\r\nRespuesta.\r\n===\r\nP2\r\n---\r\nR2";

        var r = CardUpdateParser.Parse(texto);

        Assert.Empty(r.Errors);
        Assert.Equal(2, r.Cards.Count);
        Assert.Equal("abc12345", r.Cards[0].Marker);
        Assert.Equal("¿Pregunta?", r.Cards[0].Question);
        Assert.Equal("Respuesta.", r.Cards[0].Answer);
    }
}
