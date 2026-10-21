using Chunker.Application.Services;
using Chunker.Domain.Entities;

namespace Chunker.Tests;

/// <summary>
/// Casos borde del hash de exportación (change add-vault-export, refuerzo del tester). Comprueba que
/// el hash reacciona a lo que el artefacto EMITE y no reacciona a lo que NO emite: espacios en blanco
/// que el generador descarta, hora del día (solo se emite la fecha), y campos de una nota de
/// referencia que nunca llegan al archivo.
/// </summary>
public class VaultExportHashBordesTests
{
    private static readonly Guid NoteId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private static Note CrearNota(bool esReferencia = false)
    {
        var subject = new Subject { Id = Guid.Parse("33333333-0000-0000-0000-000000000001"), Name = "Matemática" };
        var topic = new Topic { Id = Guid.Parse("44444444-0000-0000-0000-000000000001"), Name = "Álgebra", Subject = subject };
        return new Note
        {
            Id = NoteId,
            Title = "Mi Nota",
            Body = "Contenido dictado de memoria.",
            Metaphor = "Como un engranaje.",
            IsReference = esReferencia,
            Topic = topic,
            CreatedAt = new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc),
        };
    }

    [Fact]
    public void Metafora_Solo_Espacios_Tiene_El_Mismo_Hash_Que_Metafora_Nula()
    {
        // QUÉ: "   " y null producen el mismo archivo (no hay sección), así que deben tener la misma huella.
        // POR QUÉ: si difirieran, reexportar una nota sin cambio real reescribiría el vault.
        var conNulo = CrearNota();
        conNulo.Metaphor = null;
        var conEspacios = CrearNota();
        conEspacios.Metaphor = "   ";

        Assert.Equal(VaultExportService.ComputeExportHash(conNulo), VaultExportService.ComputeExportHash(conEspacios));
    }

    [Fact]
    public void La_Hora_Del_Dia_De_La_Nota_No_Cambia_El_Hash()
    {
        // QUÉ: el frontmatter emite solo yyyy-MM-dd. POR QUÉ: si la hora entrara en la huella, una
        // edición de metadatos sin efecto en el archivo forzaría una reescritura.
        var manana = CrearNota();
        var tarde = CrearNota();
        tarde.CreatedAt = new DateTime(2026, 3, 10, 18, 45, 0, DateTimeKind.Utc);

        Assert.Equal(VaultExportService.ComputeExportHash(manana), VaultExportService.ComputeExportHash(tarde));
    }

    [Fact]
    public void Renombrar_La_Materia_Cambia_El_Hash()
    {
        // QUÉ: subject aparece en el frontmatter. POR QUÉ: si no cambiara el hash, el vault conservaría
        // la materia vieja y la nota figuraría como "al día".
        var nota = CrearNota();
        var antes = VaultExportService.ComputeExportHash(nota);
        nota.Topic!.Subject!.Name = "Cálculo";

        Assert.NotEqual(antes, VaultExportService.ComputeExportHash(nota));
    }

    [Fact]
    public void Renombrar_El_Tema_Cambia_El_Hash()
    {
        // QUÉ: topic aparece en el frontmatter. POR QUÉ: mismo motivo que la materia.
        var nota = CrearNota();
        var antes = VaultExportService.ComputeExportHash(nota);
        nota.Topic!.Name = "Geometría";

        Assert.NotEqual(antes, VaultExportService.ComputeExportHash(nota));
    }

    [Fact]
    public void Course_Url_En_Blanco_Tiene_El_Mismo_Hash_Que_Course_Url_Nula()
    {
        // QUÉ: course_url solo se emite si hay dato real. POR QUÉ: un espacio no debe contar como cambio.
        var nula = CrearNota();
        nula.Topic!.Subject!.CourseUrl = null;
        var blanca = CrearNota();
        blanca.Topic!.Subject!.CourseUrl = "  ";

        Assert.Equal(VaultExportService.ComputeExportHash(nula), VaultExportService.ComputeExportHash(blanca));
    }

    [Fact]
    public void Tags_Con_Distinto_Guid_Y_Mismo_Nombre_Tienen_El_Mismo_Hash()
    {
        // QUÉ: el artefacto emite el NOMBRE del tag, no su Guid. POR QUÉ: si el hash usara el Id, un
        // re-etiquetado idéntico en texto alteraría la huella sin cambiar el archivo.
        var a = CrearNota();
        a.Tags = new List<Tag> { new() { Id = Guid.NewGuid(), Name = "alfa" } };
        var b = CrearNota();
        b.Tags = new List<Tag> { new() { Id = Guid.NewGuid(), Name = "alfa" } };

        Assert.Equal(VaultExportService.ComputeExportHash(a), VaultExportService.ComputeExportHash(b));
    }

    [Fact]
    public void Una_Nota_De_Referencia_Ignora_Metafora_Tarjetas_Y_Enlaces_En_La_Huella()
    {
        // QUÉ: en reference no se emiten metáfora, Q&A ni enlaces. POR QUÉ: si la huella los contara,
        // una nota de referencia se marcaría "con cambios pendientes" por algo que nunca viaja al vault.
        var basica = CrearNota(esReferencia: true);
        var conExtras = CrearNota(esReferencia: true);
        conExtras.Metaphor = "Otra metáfora que no debe contar.";
        conExtras.Cards.Add(new Card
        {
            Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000009"),
            Question = "¿Algo?",
            Answer = "Algo.",
        });
        conExtras.OutgoingLinks.Add(new NoteLink
        {
            Id = Guid.NewGuid(),
            FromNoteId = NoteId,
            ToNoteId = Guid.Parse("11111111-0000-0000-0000-000000000003"),
        });

        Assert.Equal(VaultExportService.ComputeExportHash(basica), VaultExportService.ComputeExportHash(conExtras));
    }

    [Fact]
    public void Cambiar_El_Cuerpo_De_Una_Referencia_Si_Cambia_El_Hash()
    {
        // QUÉ: contrapunto del test anterior: el cuerpo SÍ se emite en reference. POR QUÉ: que la
        // exclusión sea solo de lo que no viaja, no de todo.
        var nota = CrearNota(esReferencia: true);
        var antes = VaultExportService.ComputeExportHash(nota);
        nota.Body = "Otro cuerpo de referencia.";

        Assert.NotEqual(antes, VaultExportService.ComputeExportHash(nota));
    }
}
