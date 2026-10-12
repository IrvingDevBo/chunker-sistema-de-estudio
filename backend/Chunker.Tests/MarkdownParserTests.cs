using Chunker.Application.Services;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CARACTERIZACIÓN de MarkdownParser: documentan lo que el código
/// produce HOY (texto → ParsedNote), no una especificación de lo que
/// "debería" producir. Función totalmente pura: sin BD, sin HTTP, sin mocks.
/// Donde el valor sorprende, el comentario "caracteriza:" explica por qué es
/// ese y no otro, sin corregir la implementación.
/// </summary>
public class MarkdownParserTests
{
    // ---------- Frontmatter: caso completo ----------

    [Fact]
    public void Frontmatter_Completo_Extrae_Id_Titulo_Y_Tags()
    {
        var guid = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var md = $"""
            ---
            id: {guid}
            titulo: Mi Nota
            tags: [Matematica, Algebra]
            ---
            # Mi Nota
            Contenido.
            """;

        var r = MarkdownParser.Parse(md);

        Assert.Equal(guid, r.Id);
        Assert.Equal("Mi Nota", r.Titulo);
        Assert.Equal(new List<string> { "matematica", "algebra" }, r.Tags); // caracteriza: tags siempre se normalizan a minúscula
        Assert.Equal("Contenido.", r.Cuerpo);
    }

    // ---------- Sin frontmatter ----------

    [Fact]
    public void Sin_Frontmatter_No_Hay_Id_Ni_Tags_Y_Usa_El_H1_Como_Titulo()
    {
        // El contenido no empieza con "---": el bloque de frontmatter nunca se activa.
        var md = """
            # Solo Titulo
            Cuerpo simple.
            """;

        var r = MarkdownParser.Parse(md);

        Assert.Null(r.Id);
        Assert.Equal("Solo Titulo", r.Titulo); // tituloFm es null -> fallback a tituloH1
        Assert.Empty(r.Tags);
        Assert.Equal("Cuerpo simple.", r.Cuerpo);
    }

    // ---------- Titulo con comillas escapadas ----------

    [Fact]
    public void Titulo_Con_Comillas_Escapadas_Desescapa_Las_Comillas_Internas()
    {
        var md = """
            ---
            titulo: "Nota \"especial\" acá"
            ---
            Cuerpo.
            """;

        var r = MarkdownParser.Parse(md);

        // caracteriza: Trim('"') solo quita las comillas del borde (si existen),
        // y el Replace("\\\"","\"") desescapa las internas. El resultado final
        // no conserva las comillas delimitadoras pero sí las internas.
        Assert.Equal("Nota \"especial\" acá", r.Titulo);
    }

    // ---------- Id inválido se ignora silenciosamente ----------

    [Fact]
    public void Id_Invalido_Se_Ignora_Silenciosamente_Y_El_Resto_Del_Frontmatter_Se_Parsea()
    {
        var md = """
            ---
            id: no-es-un-guid
            titulo: Nota X
            ---
            Cuerpo.
            """;

        var r = MarkdownParser.Parse(md);

        // caracteriza: el "case" de id requiere Guid.TryParse exitoso; si falla,
        // la línea simplemente no entra en ningún case y no hay error ni excepción.
        Assert.Null(r.Id);
        Assert.Equal("Nota X", r.Titulo);
        Assert.Equal("Cuerpo.", r.Cuerpo);
    }

    // ---------- tituloFm ?? tituloH1 cuando no hay "titulo:" en frontmatter ----------

    [Fact]
    public void Frontmatter_Sin_Titulo_Usa_El_H1_Del_Cuerpo()
    {
        var guid = Guid.Parse("22222222-3333-4444-5555-666666666666");
        var md = $"""
            ---
            id: {guid}
            ---
            # Titulo Desde El Cuerpo
            Texto.
            """;

        var r = MarkdownParser.Parse(md);

        Assert.Equal(guid, r.Id);
        Assert.Equal("Titulo Desde El Cuerpo", r.Titulo);
    }

    // ---------- Cuerpo se corta en la primera sección especial ----------

    [Fact]
    public void Cuerpo_Se_Corta_En_Conecta_Con_Y_Los_Wikilinks_No_Se_Reimportan()
    {
        var md = """
            # T
            Linea cuerpo.

            ## Conecta con
            - [[Otra nota]]
            - [[Y otra mas]]
            """;

        var r = MarkdownParser.Parse(md);

        Assert.Equal("Linea cuerpo.", r.Cuerpo);
        Assert.DoesNotContain("Otra nota", r.Cuerpo);
        Assert.Empty(r.Cards);
    }

    [Fact]
    public void Cuerpo_Se_Corta_En_Referencia_De_Video()
    {
        var md = """
            # T
            Linea cuerpo.

            ## Referencia de video
            https://youtube.com/xyz
            """;

        var r = MarkdownParser.Parse(md);

        Assert.Equal("Linea cuerpo.", r.Cuerpo);
        Assert.DoesNotContain("youtube", r.Cuerpo);
    }

    // ---------- Metáfora se extrae y no queda en el Cuerpo ----------

    [Fact]
    public void Metafora_Se_Extrae_A_Su_Campo_Y_No_Queda_En_El_Cuerpo()
    {
        var md = """
            # T
            Primera linea.
            **Metáfora:** Es como armar un rompecabezas.
            Segunda linea.
            """;

        var r = MarkdownParser.Parse(md);

        Assert.Equal("Es como armar un rompecabezas.", r.Metafora);
        Assert.DoesNotContain("Metáfora", r.Cuerpo);
        Assert.Equal("Primera linea.\nSegunda linea.", r.Cuerpo);
    }

    // ---------- Flashcards: con y sin marker ----------

    [Fact]
    public void Flashcard_Con_Marker_De_8_Hex_Extrae_El_Marker()
    {
        var md = """
            #flashcards
            pregunta uno :: respuesta uno ^1a2b3c4d
            """;

        var r = MarkdownParser.Parse(md);

        Assert.Single(r.Cards);
        Assert.Equal("1a2b3c4d", r.Cards[0].Marker);
        Assert.Equal("pregunta uno", r.Cards[0].Pregunta);
        Assert.Equal("respuesta uno", r.Cards[0].Respuesta);
    }

    [Fact]
    public void Flashcard_Sin_Marker_Deja_Marker_Null_Es_Tarjeta_Nueva()
    {
        var md = """
            #flashcards
            pregunta dos :: respuesta dos
            """;

        var r = MarkdownParser.Parse(md);

        Assert.Single(r.Cards);
        Assert.Null(r.Cards[0].Marker); // caracteriza: Marker null significa tarjeta NUEVA para el round-trip
        Assert.Equal("pregunta dos", r.Cards[0].Pregunta);
        Assert.Equal("respuesta dos", r.Cards[0].Respuesta);
    }

    // ---------- El separador "---" antes de #flashcards se ignora ----------

    [Fact]
    public void Separador_Antes_De_Flashcards_No_Corta_El_Parseo()
    {
        var md = """
            # T
            Cuerpo acá.
            ---
            #flashcards
            preg :: resp
            """;

        var r = MarkdownParser.Parse(md);

        // caracteriza: una línea "---" dentro del cuerpo se descarta siempre
        // (no entra al Cuerpo) y no corta el parseo; es un no-op en cualquier
        // posición, no solo justo antes de "#flashcards".
        Assert.Equal("Cuerpo acá.", r.Cuerpo);
        Assert.Single(r.Cards);
        Assert.Null(r.Cards[0].Marker);
    }

    // ---------- Caso integrador: formato real emitido por el exportador ----------

    [Fact]
    public void Nota_Completa_Con_Todas_Las_Secciones_Se_Parsea_Como_Hoy()
    {
        var guid = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var md = $"""
            ---
            id: {guid}
            titulo: "Mi Nota"
            tags: [matematica, algebra]
            ---
            # Mi Nota

            Contenido del cuerpo acá.

            **Metáfora:** Es como armar un rompecabezas.

            ## Conecta con
            - [[Otra nota]]

            ## Referencia de video
            https://youtube.com/xyz

            ---

            #flashcards
            pregunta uno :: respuesta uno ^1a2b3c4d
            pregunta dos :: respuesta dos
            """;

        var r = MarkdownParser.Parse(md);

        Assert.Equal(guid, r.Id);
        Assert.Equal("Mi Nota", r.Titulo);
        Assert.Equal(new List<string> { "matematica", "algebra" }, r.Tags);
        Assert.Equal("Contenido del cuerpo acá.", r.Cuerpo);
        Assert.Equal("Es como armar un rompecabezas.", r.Metafora);
        Assert.DoesNotContain("Otra nota", r.Cuerpo);
        Assert.DoesNotContain("youtube", r.Cuerpo);

        Assert.Equal(2, r.Cards.Count);
        Assert.Equal("1a2b3c4d", r.Cards[0].Marker);
        Assert.Equal("pregunta uno", r.Cards[0].Pregunta);
        Assert.Equal("respuesta uno", r.Cards[0].Respuesta);
        Assert.Null(r.Cards[1].Marker);
        Assert.Equal("pregunta dos", r.Cards[1].Pregunta);
        Assert.Equal("respuesta dos", r.Cards[1].Respuesta);
    }
}
