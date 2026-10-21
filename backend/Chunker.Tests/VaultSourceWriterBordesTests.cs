using Chunker.Application.Services;
using Chunker.Domain.Entities;

namespace Chunker.Tests;

/// <summary>
/// Casos borde de <see cref="VaultSourceWriter"/> (change add-vault-export, refuerzo de la pasada
/// independiente del tester). Cubren lo que los tests principales no miraban: nota sin materia,
/// caracteres especiales en YAML, saltos de línea CRLF, títulos con varios caracteres prohibidos y
/// secciones opcionales con solo espacios. Función pura: sin BD, sin disco.
/// </summary>
public class VaultSourceWriterBordesTests
{
    private static readonly Guid NoteId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static Note CrearNota(Subject? subject = null, string title = "Mi Nota", string body = "Cuerpo de prueba.")
    {
        var topic = subject is null ? null : new Topic { Id = Guid.NewGuid(), Name = "Álgebra", Subject = subject };
        return new Note
        {
            Id = NoteId,
            Title = title,
            Body = body,
            Topic = topic,
            CreatedAt = new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc),
        };
    }

    [Fact]
    public void Nota_Sin_Materia_No_Emite_Subject_Topic_Ni_Course_Url()
    {
        // QUÉ: nota sin Topic (sin materia). POR QUÉ: es el caso que más se parece a una nota de
        // referencia suelta; ninguna línea opcional de materia debe aparecer ni romper el frontmatter.
        var note = CrearNota(subject: null);

        var artifact = VaultSourceWriter.Generate(note);

        Assert.StartsWith("---\ntype: source\n", artifact);
        Assert.DoesNotContain("subject:", artifact);
        Assert.DoesNotContain("topic:", artifact);
        Assert.DoesNotContain("course_url:", artifact);
        Assert.Contains("lang: und\n", artifact);
    }

    [Fact]
    public void Course_Url_Solo_Espacios_No_Emite_La_Linea()
    {
        // QUÉ: URL de curso en blanco. POR QUÉ: "solo si hay dato" significa dato real; una cadena de
        // espacios no es una URL y no debe producir "course_url:" con valor vacío.
        var note = CrearNota(new Subject { Id = Guid.NewGuid(), Name = "Matemática", CourseUrl = "   " });

        var artifact = VaultSourceWriter.Generate(note);

        Assert.DoesNotContain("course_url:", artifact);
    }

    [Fact]
    public void Nombre_De_Materia_Con_Dos_Puntos_Y_Almohadilla_Va_Entre_Comillas()
    {
        // QUÉ: ":" y "#" dentro del YAML. POR QUÉ: sin comillas, "Mate: #1" se leería como mapa anidado
        // y comentario; entre comillas el valor es texto literal.
        var note = CrearNota(new Subject { Id = Guid.NewGuid(), Name = "Mate: #1" });

        var artifact = VaultSourceWriter.Generate(note);

        Assert.Contains("subject: \"Mate: #1\"\n", artifact);
    }

    [Fact]
    public void Course_Url_Con_Almohadilla_Va_Entre_Comillas()
    {
        // QUÉ: URL con fragmento "#". POR QUÉ: en YAML plano el "#" inicia un comentario y truncaría la URL.
        var note = CrearNota(new Subject { Id = Guid.NewGuid(), Name = "Matemática", CourseUrl = "https://curso.test/a#b" });

        var artifact = VaultSourceWriter.Generate(note);

        Assert.Contains("course_url: \"https://curso.test/a#b\"\n", artifact);
    }

    [Fact]
    public void Tags_Con_Comillas_Y_Barra_Invertida_Se_Escapan()
    {
        // QUÉ: tags con " y \. POR QUÉ: Quote escapa ambos; un tag sin escapar cerraría la cadena YAML
        // y dejaría la lista de tags inválida para el vault.
        var note = CrearNota(new Subject { Id = Guid.NewGuid(), Name = "Matemática" });
        note.Tags = new List<Tag>
        {
            new() { Id = Guid.NewGuid(), Name = "c\\d" },
            new() { Id = Guid.NewGuid(), Name = "a\"b" },
        };

        var artifact = VaultSourceWriter.Generate(note);

        // Orden ordinal: 'a' antes que 'c'.
        Assert.Contains("tags: [\"a\\\"b\", \"c\\\\d\"]\n", artifact);
    }

    [Fact]
    public void Cuerpo_Con_Saltos_CRLF_Se_Emite_Solo_Con_LF()
    {
        // QUÉ: cuerpo con fin de línea Windows. POR QUÉ: el contrato usa LF; un \r suelto en el .md
        // lo vuelve distinto en el vault y en el hash no se ve, así que hay que normalizarlo aquí.
        var note = CrearNota(body: "Línea uno.\r\nLínea dos.\r\n");

        var artifact = VaultSourceWriter.Generate(note);

        Assert.DoesNotContain("\r", artifact);
        Assert.Contains("## Content\nLínea uno.\nLínea dos.\n", artifact);
    }

    [Fact]
    public void Metafora_Solo_Espacios_No_Emite_La_Seccion()
    {
        // QUÉ: metáfora en blanco. POR QUÉ: "solo si tiene dato" (igual que el generador y el hash);
        // una sección "## Metaphor" vacía sería ruido en el artefacto.
        var note = CrearNota();
        note.Metaphor = "   \n  ";

        var artifact = VaultSourceWriter.Generate(note);

        Assert.DoesNotContain("## Metaphor", artifact);
    }

    [Fact]
    public void Nombre_Con_Caracteres_Prohibidos_Multiples_Reemplaza_Cada_Uno()
    {
        // QUÉ: todos los caracteres prohibidos a la vez. POR QUÉ: el saneado es carácter a carácter;
        // un test con un solo símbolo no garantiza que los demás también se reemplacen.
        var note = CrearNota(title: "a/b\\c:d*e?f\"g<h>i|j");

        var nombre = VaultSourceWriter.FileName(note);

        Assert.Equal("a-b-c-d-e-f-g-h-i-j (source).md", nombre);
    }

    [Fact]
    public void Nombre_Recorta_Espacios_Que_Quedan_Alrededor_Del_Saneado()
    {
        // QUÉ: espacios alrededor de caracteres prohibidos. POR QUÉ: el Trim se aplica DESPUÉS de
        // reemplazar; el resultado debe ser un nombre limpio, sin espacio antes del guion.
        var note = CrearNota(title: " /Hola: ");

        var nombre = VaultSourceWriter.FileName(note);

        Assert.Equal("-Hola- (source).md", nombre);
    }

    [Fact]
    public void Respuesta_Con_Dos_Puntos_Dobles_Se_Emite_Tal_Cual_Como_Dato()
    {
        // QUÉ: el "::" viene del TEXTO del usuario, no del formato. POR QUÉ lo fijamos: el contrato
        // prohíbe el separador de tarjeta nativa como MARCADOR; aquí el texto dictado sí puede contenerlo.
        // Este test documenta el comportamiento actual para que Irving decida si debe escaparse.
        var note = CrearNota();
        note.Cards.Add(new Card
        {
            Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"),
            Question = "¿Qué separa?",
            Answer = "Pregunta :: respuesta",
        });

        var artifact = VaultSourceWriter.Generate(note);

        // Sin marcador de tarjeta nativa en la sección de tarjetas (la línea de datos empieza por "  A: ").
        Assert.Contains("  A: Pregunta :: respuesta\n", artifact);
        Assert.DoesNotContain("#flashcards", artifact);
    }
}
