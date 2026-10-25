using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 5.1 (spec card-update-import, "Formato de tarjetas con metadatos opcionales"):
/// el parser puro reconoce el formato de Bancos (<c>===</c> entre tarjetas, <c>---</c> entre
/// pregunta/respuesta/metáfora) más una PRIMERA línea de metadatos opcional
/// (<c>^marcador</c> o <c>^nueva-de marcador</c>), conserva el texto multilínea con código y
/// numera los errores por tarjeta mal formada. No toca la base: es una función pura.
/// </summary>
public class CardUpdateParserTests
{
    [Fact]
    public void Tarjeta_Con_Marcador_Se_Interpreta_Como_Version_De_Esa_Tarjeta()
    {
        var texto = "^abc12345\n¿Qué es un índice?\n---\nUna estructura que acelera la búsqueda.";

        var r = CardUpdateParser.Parse(texto);

        Assert.Empty(r.Errors);
        var tarjeta = Assert.Single(r.Cards);
        Assert.Equal("abc12345", tarjeta.Marker);
        Assert.Null(tarjeta.NewFromMarker);
        Assert.Equal("¿Qué es un índice?", tarjeta.Question);
        Assert.Equal("Una estructura que acelera la búsqueda.", tarjeta.Answer);
        Assert.Null(tarjeta.Metaphor);
    }

    [Fact]
    public void Respuesta_Multilinea_Con_Codigo_Se_Conserva_Completa()
    {
        var respuesta = "Primero esto:\n\n```csharp\nvar x = 1;\nConsole.WriteLine(x);\n```\n\ny listo.";
        var texto = $"Pregunta larga\n---\n{respuesta}";

        var r = CardUpdateParser.Parse(texto);

        var tarjeta = Assert.Single(r.Cards);
        Assert.Equal(respuesta, tarjeta.Answer);
        // El bloque de código queda intacto, con sus saltos de línea.
        Assert.Contains("```csharp", tarjeta.Answer);
        Assert.Contains("Console.WriteLine(x);", tarjeta.Answer);
    }

    [Fact]
    public void Metafora_Es_El_Tercer_Segmento_Opcional()
    {
        var texto = "P\n---\nR\n---\nComo una agenda telefónica.";

        var tarjeta = Assert.Single(CardUpdateParser.Parse(texto).Cards);

        Assert.Equal("Como una agenda telefónica.", tarjeta.Metaphor);
    }

    [Fact]
    public void Varias_Tarjetas_Separadas_Por_Igual()
    {
        var texto = "P1\n---\nR1\n===\n^abc12345\nP2\n---\nR2";

        var r = CardUpdateParser.Parse(texto);

        Assert.Equal(2, r.Cards.Count);
        Assert.Null(r.Cards[0].Marker);
        Assert.Equal("abc12345", r.Cards[1].Marker);
    }

    [Fact]
    public void Nueva_De_Marca_La_Tarjeta_Como_Particion_De_Otra()
    {
        var texto = "^nueva-de abc12345\n¿Y los índices compuestos?\n---\nCubren varias columnas.";

        var tarjeta = Assert.Single(CardUpdateParser.Parse(texto).Cards);

        Assert.Equal("abc12345", tarjeta.NewFromMarker);
        Assert.Null(tarjeta.Marker);
    }

    [Fact]
    public void Tarjeta_Sin_Separador_Es_Error_Con_Su_Numero()
    {
        var texto = "P1\n---\nR1\n===\nTarjeta sin separador";

        var r = CardUpdateParser.Parse(texto);

        Assert.Single(r.Cards); // solo la primera, bien formada
        var error = Assert.Single(r.Errors);
        Assert.Contains("2", error); // nombra la tarjeta 2
    }

    [Fact]
    public void Tarjeta_Con_Pregunta_O_Respuesta_Vacia_Es_Error()
    {
        var texto = "\n---\nSolo respuesta, sin pregunta.";

        var r = CardUpdateParser.Parse(texto);

        Assert.Empty(r.Cards);
        Assert.Single(r.Errors);
    }

    [Fact]
    public void Metadatos_Mal_Formados_Son_Error()
    {
        // Una línea que empieza con ^ pero no es ni marcador de 8 hex ni nueva-de.
        var texto = "^noesunmarcador\nP\n---\nR";

        var r = CardUpdateParser.Parse(texto);

        Assert.Empty(r.Cards);
        Assert.Single(r.Errors);
    }

    [Fact]
    public void Texto_Vacio_No_Da_Ni_Tarjetas_Ni_Errores()
    {
        var r = CardUpdateParser.Parse("   \n\n  ");

        Assert.Empty(r.Cards);
        Assert.Empty(r.Errors);
    }
}
