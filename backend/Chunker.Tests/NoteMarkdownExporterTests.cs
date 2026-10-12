using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de CARACTERIZACIÓN de NoteMarkdownExporter: documentan la estructura
/// que `Generar` produce HOY a partir de una Note en memoria (sin BD, sin
/// HTTP), no una especificación de lo que "debería" producir. Donde el valor
/// sorprende, el comentario "caracteriza:" explica por qué es ese y no otro,
/// sin corregir la implementación ni las entidades de Domain.
///
/// caracteriza: el doc-comment de NoteMarkdownExporter.cs dice que el bloque
/// #flashcards lo "añadirá la Fase 3 cuando existan tarjetas", pero el código
/// YA lo emite hoy (si nota.Cards.Count > 0). Este archivo caracteriza el
/// comportamiento REAL (el bloque sí se emite); el comentario desactualizado
/// en el archivo de producción queda fuera de alcance de este change.
/// </summary>
public class NoteMarkdownExporterTests
{
    private static string Normalizar(string texto) => texto.Replace("\r\n", "\n");

    private static Note CrearNotaMinima()
    {
        return new Note
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Titulo = "Nota mínima",
            Cuerpo = "Cuerpo simple.",
            CreatedAt = new DateTime(2026, 3, 15, 0, 0, 0, DateTimeKind.Utc),
        };
    }

    // ---------- Caso completo: todas las secciones presentes ----------

    [Fact]
    public void Generar_Nota_Completa_Produce_Todas_Las_Secciones_En_Orden()
    {
        var subject = new Subject { Id = Guid.NewGuid(), Nombre = "Matemática" };
        var topic = new Topic { Id = Guid.NewGuid(), Nombre = "Álgebra", Subject = subject };

        var notaB = new Note { Id = Guid.NewGuid(), Titulo = "Nota Beta" };
        var notaA = new Note { Id = Guid.NewGuid(), Titulo = "Nota Alfa" };

        var videoZ = new VideoReference { Id = Guid.NewGuid(), Titulo = "Zeta video", Url = "https://ej.com/z" };
        var videoA = new VideoReference { Id = Guid.NewGuid(), Titulo = "Alfa video", Url = "https://ej.com/a" };

        // Marker = Id.ToString("N")[..8] -> fijamos los Guid para que el
        // marcador esperado sea predecible.
        var cardTarde = new Card
        {
            Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000000"),
            Pregunta = "¿Pregunta uno?",
            Respuesta = "Respuesta uno",
            CreatedAt = new DateTime(2026, 3, 16, 0, 0, 0, DateTimeKind.Utc),
        };
        var cardTemprana = new Card
        {
            Id = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000000"),
            Pregunta = "¿Pregunta dos?",
            // Respuesta multilínea: AplanarRespuesta debe aplanarla a una sola línea.
            Respuesta = "Primera línea\nSegunda línea\r\nTercera línea",
            CreatedAt = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
        };

        var nota = new Note
        {
            Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
            Titulo = "Mi Nota",
            Cuerpo = "Contenido del cuerpo acá.",
            Metafora = "Es como armar un rompecabezas.",
            Topic = topic,
            CreatedAt = new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc),
            Tags = new List<Tag>
            {
                new() { Id = Guid.NewGuid(), Nombre = "zeta" },
                new() { Id = Guid.NewGuid(), Nombre = "alfa" },
            },
            LinksSalientes = new List<NoteLink>
            {
                new() { Id = Guid.NewGuid(), To = notaB },
                new() { Id = Guid.NewGuid(), To = notaA },
            },
            Videos = new List<VideoReference> { videoZ, videoA },
            Cards = new List<Card> { cardTarde, cardTemprana },
        };

        var resultado = Normalizar(NoteMarkdownExporter.Generar(nota));

        // --- Frontmatter
        Assert.Contains($"id: {nota.Id}", resultado);
        Assert.Contains("titulo: \"Mi Nota\"", resultado);
        Assert.Contains("materia: Matemática", resultado);
        Assert.Contains("tema: Álgebra", resultado);
        // caracteriza: los tags se ordenan alfabéticamente pero NO se
        // normalizan a minúscula en el exportador (a diferencia del parser).
        Assert.Contains("tags: [alfa, zeta]", resultado);
        Assert.Contains("fecha: 2026-03-10", resultado);
        Assert.Contains("tecnica: recuerdo-activo", resultado);

        // --- Título + cuerpo
        Assert.Contains("# Mi Nota\n\nContenido del cuerpo acá.", resultado);

        // --- Metáfora
        Assert.Contains("**Metáfora:** Es como armar un rompecabezas.", resultado);

        // --- Conecta con: títulos ordenados alfabéticamente (Alfa antes de Beta)
        Assert.Contains("## Conecta con\n- [[Nota Alfa]]\n- [[Nota Beta]]", resultado);

        // --- Referencia de video: ordenado por título (Alfa antes de Zeta)
        Assert.Contains(
            "## Referencia de video\n- [Alfa video](https://ej.com/a) — transcripción guardada en el sistema\n" +
            "- [Zeta video](https://ej.com/z) — transcripción guardada en el sistema",
            resultado);

        // --- Flashcards: ordenadas por CreatedAt (cardTemprana antes de cardTarde),
        // con la respuesta multilínea aplanada a una sola línea con espacios.
        var bloqueFlashcards =
            "---\n#flashcards\n" +
            "¿Pregunta dos? :: Primera línea Segunda línea Tercera línea ^bbbbbbbb\n" +
            "¿Pregunta uno? :: Respuesta uno ^aaaaaaaa";
        Assert.Contains(bloqueFlashcards, resultado);

        // --- Orden global de las secciones
        var idxFrontmatterCierre = resultado.IndexOf("---\n\n", StringComparison.Ordinal);
        var idxTitulo = resultado.IndexOf("# Mi Nota", StringComparison.Ordinal);
        var idxMetafora = resultado.IndexOf("**Metáfora:**", StringComparison.Ordinal);
        var idxConecta = resultado.IndexOf("## Conecta con", StringComparison.Ordinal);
        var idxVideo = resultado.IndexOf("## Referencia de video", StringComparison.Ordinal);
        var idxFlashcards = resultado.IndexOf("#flashcards", StringComparison.Ordinal);

        Assert.True(idxFrontmatterCierre < idxTitulo);
        Assert.True(idxTitulo < idxMetafora);
        Assert.True(idxMetafora < idxConecta);
        Assert.True(idxConecta < idxVideo);
        Assert.True(idxVideo < idxFlashcards);
    }

    // ---------- Caso mínimo: secciones opcionales ausentes ----------

    [Fact]
    public void Generar_Nota_Minima_Omite_Metafora_Conecta_Video_Y_Flashcards()
    {
        var nota = CrearNotaMinima();

        var resultado = Normalizar(NoteMarkdownExporter.Generar(nota));

        Assert.Contains("# Nota mínima\n\nCuerpo simple.", resultado);
        Assert.DoesNotContain("**Metáfora:**", resultado);
        Assert.DoesNotContain("## Conecta con", resultado);
        Assert.DoesNotContain("## Referencia de video", resultado);
        Assert.DoesNotContain("#flashcards", resultado);

        // Sin Topic/Subject asignados: las líneas quedan vacías después del label.
        Assert.Contains("materia: \n", resultado);
        Assert.Contains("tema: \n", resultado);

        // Sin Tags: lista vacía en el frontmatter.
        Assert.Contains("tags: []", resultado);
    }

    // ---------- Escape de comillas en el título (EscaparYaml) ----------

    [Fact]
    public void Generar_Titulo_Con_Comillas_Escapa_Las_Comillas_En_El_Frontmatter()
    {
        var nota = CrearNotaMinima();
        nota.Titulo = "Nota \"especial\" con comillas";

        var resultado = Normalizar(NoteMarkdownExporter.Generar(nota));

        Assert.Contains("titulo: \"Nota \\\"especial\\\" con comillas\"", resultado);
        // El # Título del cuerpo NO pasa por EscaparYaml: las comillas quedan tal cual.
        Assert.Contains("# Nota \"especial\" con comillas", resultado);
    }

    // ---------- NombreArchivo: saneo de caracteres inválidos ----------

    [Theory]
    [InlineData("Título: con dos puntos", "Título- con dos puntos.md")]
    [InlineData("Ruta/con?barras", "Ruta-con-barras.md")]
    public void NombreArchivo_Sanea_Caracteres_Invalidos_Y_Agrega_Extension(string titulo, string esperado)
    {
        var nota = CrearNotaMinima();
        nota.Titulo = titulo;

        var resultado = NoteMarkdownExporter.NombreArchivo(nota);

        Assert.Equal(esperado, resultado);
        Assert.EndsWith(".md", resultado);
    }

    [Fact]
    public void NombreArchivo_Titulo_Sin_Caracteres_Invalidos_Queda_Igual_Mas_Extension()
    {
        var nota = CrearNotaMinima();
        nota.Titulo = "Titulo Normal";

        var resultado = NoteMarkdownExporter.NombreArchivo(nota);

        Assert.Equal("Titulo Normal.md", resultado);
    }
}
