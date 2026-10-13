using Chunker.Application.DTOs.Import;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Tests.Fakes;
using FluentValidation;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tests de ImportService (tarea 4.2 de import-reject-invalid-id) con FAKES en memoria:
/// sin BD, sin HTTP. Los datos [TEST] de la base real no aplican aquí.
/// Verifican la clasificación del id del frontmatter (spec markdown-import):
///  - id corrupto o vacío -> "id-invalido", sin tocar nada (y su detalle no
///    encabeza aconsejando crear la nota);
///  - id ausente -> "sin-id" (regresión);
///  - id GUID inexistente -> "no-encontrada" (regresión);
///  - lote mixto: el corrupto no impide reconciliar al sano.
/// Los tests marcados ROJO fallan HOY a propósito: ImportService todavía no usa
/// IdInvalido (tarea 2.1). No se "arreglan" tocando producción.
/// </summary>
public class ImportServiceTests
{
    // Escenario reutilizable: un ImportService cableado con fakes que el test puede inspeccionar.
    private sealed class Escenario
    {
        public FakeNoteRepository Notas { get; } = new();
        public FakeRepository<Card> Tarjetas { get; } = new();
        public FakeRepository<ImportLog> Logs { get; } = new();
        public FakeNoteService NoteService { get; }
        public FakeCardService CardService { get; } = new();
        public FakeUnitOfWork UnitOfWork { get; } = new();
        public ImportService Servicio { get; }

        public Escenario()
        {
            NoteService = new FakeNoteService(Notas);
            // InlineValidator sin reglas: la validación de entrada pasa siempre,
            // así el test se concentra en la clasificación del id.
            Servicio = new ImportService(
                Notas, Tarjetas, Logs, NoteService, CardService, UnitOfWork,
                new InlineValidator<ImportRequestDto>());
        }

        /// <summary>Verdadero si NO hubo ninguna escritura sobre notas ni tarjetas.</summary>
        public bool SinEscrituras =>
            NoteService.Updates.Count == 0
            && NoteService.SetTagsCalls.Count == 0
            && CardService.Creadas.Count == 0
            && CardService.Actualizadas.Count == 0
            && Notas.Actualizados.Count == 0
            && Tarjetas.Actualizados.Count == 0;
    }

    private static Note NotaExistente(Guid id, string titulo) => new()
    {
        Id = id,
        TopicId = Guid.NewGuid(),
        Title = titulo,
        Body = "Cuerpo viejo.",
        CreatedAt = DateTime.UtcNow,
        ContentHash = "hash-viejo",
    };

    private static ImportRequestDto Pedido(params ImportFileDto[] archivos)
        => new(archivos.ToList());

    // ---------- 1) Id corrupto ----------

    [Fact]
    public async Task Id_Corrupto_Devuelve_Status_Id_Invalido_Sin_Tocar_Nada()
    {
        // ROJO esperado: hoy id corrupto -> parsed.Id is null -> "sin-id".
        var esc = new Escenario();
        var guid = Guid.NewGuid();
        esc.Notas.Items.Add(NotaExistente(guid, "Nota intacta"));

        var md = "---\nid: no-es-un-guid\ntitulo: Otro titulo\n---\n# Otro titulo\nCuerpo nuevo.";
        var resumen = await esc.Servicio.ImportAsync(Pedido(new ImportFileDto("corrupto.md", md)));

        var r = Assert.Single(resumen.Files);
        Assert.Equal("id-invalido", r.Status);
        Assert.Equal(0, r.CardsAdded);
        Assert.Equal(0, r.CardsUpdated);
        Assert.True(esc.SinEscrituras, "un id inválido no debe modificar notas ni tarjetas");
    }

    // ---------- 2) Id vacío ----------

    [Fact]
    public async Task Id_Vacio_Devuelve_Status_Id_Invalido_No_Sin_Id()
    {
        // ROJO esperado: hoy "id: " vacío también cae en Id==null -> "sin-id".
        // Es el caso que el design (Riesgos) fija como id-invalido: una clave id
        // presente casi siempre vino de un export, así que la nota probablemente existe.
        var esc = new Escenario();
        var md = "---\nid: \ntitulo: Algo\n---\n# Algo\nCuerpo.";
        var resumen = await esc.Servicio.ImportAsync(Pedido(new ImportFileDto("vacio.md", md)));

        var r = Assert.Single(resumen.Files);
        Assert.Equal("id-invalido", r.Status);
        Assert.Equal(0, r.CardsAdded);
        Assert.Equal(0, r.CardsUpdated);
        Assert.True(esc.SinEscrituras, "un id vacío no debe modificar notas ni tarjetas");
    }

    // ---------- 3) Mensaje del id-invalido ----------

    [Fact]
    public async Task Detalle_Id_Invalido_No_Encabeza_Con_Crear_Y_Menciona_Reexportar()
    {
        // ROJO esperado: hoy el detalle es "El frontmatter no tiene 'id': crea la nota...",
        // no menciona "reexport". La spec exige que el detalle de id-invalido indique
        // reexportar (si la nota ya existe) y NO encabece aconsejando crear.
        var esc = new Escenario();
        var md = "---\nid: no-es-un-guid\ntitulo: Otro titulo\n---\n# Otro titulo\nCuerpo nuevo.";
        var resumen = await esc.Servicio.ImportAsync(Pedido(new ImportFileDto("corrupto.md", md)));

        var r = Assert.Single(resumen.Files);
        Assert.NotNull(r.Detail);

        // Encabezado: ignoramos espacios iniciales y comparamos en minúsculas.
        // "creal" de la regla queda cubierto por el prefijo "crea".
        var inicio = r.Detail!.TrimStart().ToLowerInvariant();
        Assert.False(inicio.StartsWith("crea") || inicio.StartsWith("creá"),
            $"el detalle de id-invalido no debe encabezar aconsejando crear la nota. Detail: \"{r.Detail}\"");

        Assert.Contains("reexport", r.Detail.ToLowerInvariant());
    }

    // ---------- 4) Lote mixto ----------

    [Fact]
    public async Task Lote_Mixto_Corrupto_No_Impide_Reconciliar_Al_Sano()
    {
        // ROJO esperado: hoy el corrupto da "sin-id" (la primera aserción falla).
        // Mide el aislamiento por archivo (spec: "Aislamiento por archivo dentro de un lote").
        var esc = new Escenario();
        var idSano = Guid.NewGuid();
        esc.Notas.Items.Add(NotaExistente(idSano, "Titulo viejo"));
        var notaCorruptaId = Guid.NewGuid();
        esc.Notas.Items.Add(NotaExistente(notaCorruptaId, "Nota que no debe cambiar"));

        var corrupto = "---\nid: no-es-un-guid\ntitulo: Cambio que no debe entrar\n---\n# Cambio que no debe entrar\nCuerpo.";
        var sano = $"---\nid: {idSano}\ntitulo: Titulo nuevo\n---\n# Titulo nuevo\nCuerpo nuevo.";

        var resumen = await esc.Servicio.ImportAsync(Pedido(
            new ImportFileDto("corrupto.md", corrupto),
            new ImportFileDto("sano.md", sano)));

        Assert.Equal(2, resumen.Files.Count);

        var rCorrupto = resumen.Files.Single(f => f.Name == "corrupto.md");
        Assert.Equal("id-invalido", rCorrupto.Status);
        Assert.Equal(0, rCorrupto.CardsAdded);
        Assert.Equal(0, rCorrupto.CardsUpdated);

        var rSano = resumen.Files.Single(f => f.Name == "sano.md");
        Assert.Equal("actualizada", rSano.Status);

        // Solo el sano suma al resumen de notas.
        Assert.Equal(1, resumen.NotesUpdated);

        // El fake de notas: la nota del corrupto no se tocó; la del sano sí cambió.
        var notaDelCorrupto = esc.Notas.Items.Single(n => n.Id == notaCorruptaId);
        Assert.Equal("Nota que no debe cambiar", notaDelCorrupto.Title);
        Assert.DoesNotContain(esc.NoteService.Updates, u => u.Id == notaCorruptaId);

        var notaDelSano = esc.Notas.Items.Single(n => n.Id == idSano);
        Assert.Equal("Titulo nuevo", notaDelSano.Title);
    }

    // ---------- 5) Regresión: id ausente -> sin-id ----------

    [Fact]
    public async Task Sin_Clave_Id_Devuelve_Status_Sin_Id()
    {
        // VERDE esperado: ausencia de la clave id sigue siendo "sin-id".
        // No se asserta el texto del detalle: puede seguir aconsejando crear la nota.
        var esc = new Escenario();
        var md = "# Nota sin id\nCuerpo simple.";
        var resumen = await esc.Servicio.ImportAsync(Pedido(new ImportFileDto("sin-id.md", md)));

        var r = Assert.Single(resumen.Files);
        Assert.Equal("sin-id", r.Status);
        Assert.Equal(0, r.CardsAdded);
        Assert.Equal(0, r.CardsUpdated);
        Assert.True(esc.SinEscrituras);
    }

    // ---------- 6) Regresión: GUID inexistente -> no-encontrada ----------

    [Fact]
    public async Task Guid_Valido_Inexistente_Devuelve_Status_No_Encontrada()
    {
        // VERDE esperado: un GUID bien formado que no está en la base sigue siendo "no-encontrada".
        var esc = new Escenario();
        var md = $"---\nid: {Guid.NewGuid()}\ntitulo: Huerfana\n---\n# Huerfana\nCuerpo.";
        var resumen = await esc.Servicio.ImportAsync(Pedido(new ImportFileDto("huerfana.md", md)));

        var r = Assert.Single(resumen.Files);
        Assert.Equal("no-encontrada", r.Status);
        Assert.Equal(0, r.CardsAdded);
        Assert.Equal(0, r.CardsUpdated);
        Assert.True(esc.SinEscrituras);
    }
}
