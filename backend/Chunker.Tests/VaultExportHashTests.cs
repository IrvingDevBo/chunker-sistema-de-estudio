using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Hash de exportación (change add-vault-export, tareas 4.3 y 4.4). Es el hash que decide si
/// reexportar reescribe el archivo: debe ser DETERMINISTA (misma nota → mismo hash), CAMBIAR con
/// todo lo que se emite (cuerpo, metáfora, tags, course_url, tarjetas, enlaces, título) e
/// INDEPENDIENTE del orden en que EF devuelva tags, tarjetas o enlaces.
/// </summary>
public class VaultExportHashTests
{
    private static readonly Guid NoteId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid TarjetaA = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid TarjetaB = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");
    private static readonly Guid Destino1 = Guid.Parse("11111111-0000-0000-0000-000000000001");
    private static readonly Guid Destino2 = Guid.Parse("11111111-0000-0000-0000-000000000002");

    // Nota completa y FIJA (ids y fechas constantes) para que dos llamadas construyan lo mismo.
    // Los tests la mutan para comprobar que el hash reacciona a cada cambio.
    private static Note CrearNota(string? courseUrl = "https://curso.test/react", string? metaphor = "Como un engranaje.")
    {
        var subject = new Subject { Id = Guid.Parse("33333333-0000-0000-0000-000000000001"), Name = "Matemática", CourseUrl = courseUrl };
        var topic = new Topic { Id = Guid.Parse("44444444-0000-0000-0000-000000000001"), Name = "Álgebra", Subject = subject };

        var nota = new Note
        {
            Id = NoteId,
            Title = "Mi Nota",
            Body = "Contenido dictado de memoria.",
            Metaphor = metaphor,
            Topic = topic,
            CreatedAt = new DateTime(2026, 3, 10, 0, 0, 0, DateTimeKind.Utc),
            Tags = new List<Tag>
            {
                new() { Id = Guid.Parse("55555555-0000-0000-0000-000000000001"), Name = "alfa" },
                new() { Id = Guid.Parse("55555555-0000-0000-0000-000000000002"), Name = "zeta" },
            },
        };

        nota.Cards.Add(new Card { Id = TarjetaA, Question = "¿Uno?", Answer = "Primera" });
        nota.Cards.Add(new Card { Id = TarjetaB, Question = "¿Dos?", Answer = "Segunda" });

        nota.OutgoingLinks.Add(new NoteLink { Id = Guid.NewGuid(), FromNoteId = NoteId, ToNoteId = Destino1 });
        nota.OutgoingLinks.Add(new NoteLink { Id = Guid.NewGuid(), FromNoteId = NoteId, ToNoteId = Destino2 });

        return nota;
    }

    [Fact]
    public void Misma_Nota_Produce_Mismo_Hash()
    {
        // QUÉ: determinismo. POR QUÉ: si el mismo contenido diera hashes distintos, la
        // reexportación reescribiría archivos sin que nada cambiara.
        var hash1 = VaultExportService.ComputeExportHash(CrearNota());
        var hash2 = VaultExportService.ComputeExportHash(CrearNota());

        Assert.Equal(hash1, hash2);
    }

    [Fact]
    public void El_Hash_Es_Sha256_En_Hex_Minuscula_De_64_Caracteres()
    {
        // POR QUÉ: la columna ExportHash está limitada a 64 caracteres (SHA-256 hex).
        var hash = VaultExportService.ComputeExportHash(CrearNota());

        Assert.Matches("^[0-9a-f]{64}$", hash);
    }

    [Fact]
    public void Cambiar_El_Cuerpo_Cambia_El_Hash()
    {
        var original = VaultExportService.ComputeExportHash(CrearNota());
        var nota = CrearNota();
        nota.Body = "Otro cuerpo.";

        Assert.NotEqual(original, VaultExportService.ComputeExportHash(nota));
    }

    [Fact]
    public void Cambiar_La_Metafora_Cambia_El_Hash()
    {
        var original = VaultExportService.ComputeExportHash(CrearNota());
        var nota = CrearNota(metaphor: "Otra metáfora.");

        Assert.NotEqual(original, VaultExportService.ComputeExportHash(nota));
    }

    [Fact]
    public void Quitar_La_Metafora_Cambia_El_Hash()
    {
        var original = VaultExportService.ComputeExportHash(CrearNota());
        var nota = CrearNota(metaphor: null);

        Assert.NotEqual(original, VaultExportService.ComputeExportHash(nota));
    }

    [Fact]
    public void Cambiar_El_Titulo_Cambia_El_Hash()
    {
        // POR QUÉ: el título sale en "# ..." y en el nombre del archivo. Si no entrara al hash,
        // renombrar una nota no reescribiría el archivo ni limpiaría el viejo (tarea 4.5).
        var original = VaultExportService.ComputeExportHash(CrearNota());
        var nota = CrearNota();
        nota.Title = "Otro título";

        Assert.NotEqual(original, VaultExportService.ComputeExportHash(nota));
    }

    [Fact]
    public void Cambiar_El_Course_Url_Cambia_El_Hash()
    {
        var original = VaultExportService.ComputeExportHash(CrearNota());
        var nota = CrearNota(courseUrl: "https://otro.test/curso");

        Assert.NotEqual(original, VaultExportService.ComputeExportHash(nota));
    }

    [Fact]
    public void Quitar_El_Course_Url_Cambia_El_Hash()
    {
        var original = VaultExportService.ComputeExportHash(CrearNota());
        var nota = CrearNota(courseUrl: null);

        Assert.NotEqual(original, VaultExportService.ComputeExportHash(nota));
    }

    [Fact]
    public void Agregar_Un_Tag_Cambia_El_Hash()
    {
        var original = VaultExportService.ComputeExportHash(CrearNota());
        var nota = CrearNota();
        nota.Tags.Add(new Tag { Id = Guid.NewGuid(), Name = "nuevo" });

        Assert.NotEqual(original, VaultExportService.ComputeExportHash(nota));
    }

    [Fact]
    public void Editar_Una_Tarjeta_Cambia_El_Hash()
    {
        // POR QUÉ: la respuesta de una tarjeta viaja en el artefacto; editarla debe marcar la nota
        // como "con cambios pendientes" y reexportarla.
        var original = VaultExportService.ComputeExportHash(CrearNota());
        var nota = CrearNota();
        nota.Cards.First(c => c.Id == TarjetaA).Answer = "Respuesta corregida";

        Assert.NotEqual(original, VaultExportService.ComputeExportHash(nota));
    }

    [Fact]
    public void Agregar_Una_Tarjeta_Cambia_El_Hash()
    {
        var original = VaultExportService.ComputeExportHash(CrearNota());
        var nota = CrearNota();
        nota.Cards.Add(new Card { Id = Guid.Parse("cccccccc-0000-0000-0000-000000000003"), Question = "¿Tres?", Answer = "Tercera" });

        Assert.NotEqual(original, VaultExportService.ComputeExportHash(nota));
    }

    [Fact]
    public void Borrar_Una_Tarjeta_Cambia_El_Hash()
    {
        var original = VaultExportService.ComputeExportHash(CrearNota());
        var nota = CrearNota();
        nota.Cards.Remove(nota.Cards.First(c => c.Id == TarjetaB));

        Assert.NotEqual(original, VaultExportService.ComputeExportHash(nota));
    }

    [Fact]
    public void Agregar_Un_Enlace_Cambia_El_Hash()
    {
        var original = VaultExportService.ComputeExportHash(CrearNota());
        var nota = CrearNota();
        nota.OutgoingLinks.Add(new NoteLink { Id = Guid.NewGuid(), FromNoteId = NoteId, ToNoteId = Guid.NewGuid() });

        Assert.NotEqual(original, VaultExportService.ComputeExportHash(nota));
    }

    [Fact]
    public void El_Orden_De_Tags_Tarjetas_Y_Enlaces_No_Cambia_El_Hash()
    {
        // QUÉ: serialización canónica. POR QUÉ: EF no garantiza el orden de las colecciones entre
        // corridas; si el orden moviera el hash, habría reescrituras falsas.
        var original = VaultExportService.ComputeExportHash(CrearNota());

        var nota = CrearNota();
        nota.Tags = nota.Tags.Reverse().ToList();
        nota.Cards = nota.Cards.Reverse().ToList();
        nota.OutgoingLinks = nota.OutgoingLinks.Reverse().ToList();

        Assert.Equal(original, VaultExportService.ComputeExportHash(nota));
    }
}
