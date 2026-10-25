using Chunker.Application.DTOs.Import;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 5.2 (spec card-update-import): el PLAN del importador resuelve los marcadores en TODA la base
/// (no solo en la nota de origen), trata un marcador desconocido/repetido/ambiguo como error, crea las
/// tarjetas sin metadatos en la nota de destino (y sin destino es error), y <c>^nueva-de</c> crea en la
/// nota de la original. "Sin cambios" no toca la tarjeta. Se prueba contra la base aislada de la fábrica.
/// </summary>
public class CardUpdatePlanTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    private static async Task<T> ConServicioAsync<T>(
        ChunkerWebApplicationFactory fabrica, Func<ICardUpdateImportService, Task<T>> uso)
    {
        using var scope = fabrica.Services.CreateScope();
        var svc = scope.ServiceProvider.GetRequiredService<ICardUpdateImportService>();
        return await uso(svc);
    }

    [Fact]
    public async Task Marcador_De_Otra_Nota_Se_Actualiza_Busqueda_Global()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (notaA, notaB, cardEnB) = await SembrarDosNotasAsync(fabrica, "abc12345");

        // Importo desde la nota A, pero el marcador es de una tarjeta de la nota B.
        var req = new CardUpdateRequestDto(
            "^abc12345\nPregunta nueva\n---\nRespuesta nueva",
            new CardUpdateContextDto("note", NoteId: notaA));

        var preview = await ConServicioAsync(fabrica, s => s.PreviewAsync(req));

        Assert.Empty(preview.Errors);
        Assert.Equal(1, preview.Updates);
        Assert.Equal(0, preview.Creates);
    }

    [Fact]
    public async Task Marcador_Desconocido_Es_Error_Y_No_Crea()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarDosNotasAsync(fabrica, "abc12345");

        var req = new CardUpdateRequestDto(
            "^ffffffff\nP\n---\nR",
            new CardUpdateContextDto("note", NoteId: Guid.NewGuid()));

        var preview = await ConServicioAsync(fabrica, s => s.PreviewAsync(req));

        Assert.Equal(0, preview.Creates);
        Assert.Equal(0, preview.Updates);
        Assert.Contains(preview.Errors, e => e.Contains("ffffffff"));
    }

    [Fact]
    public async Task Marcador_Repetido_Es_Error()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarDosNotasAsync(fabrica, "abc12345");

        var req = new CardUpdateRequestDto(
            "^abc12345\nP1\n---\nR1\n===\n^abc12345\nP2\n---\nR2",
            new CardUpdateContextDto("selection"));

        var preview = await ConServicioAsync(fabrica, s => s.PreviewAsync(req));

        Assert.Contains(preview.Errors, e => e.Contains("abc12345") && e.Contains("más de una"));
    }

    [Fact]
    public async Task Marcador_Ambiguo_Es_Error()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        // Dos tarjetas con el MISMO prefijo de 8 hex ("abc12345").
        await SembrarAmbiguasAsync(fabrica);

        var req = new CardUpdateRequestDto(
            "^abc12345\nP\n---\nR",
            new CardUpdateContextDto("selection"));

        var preview = await ConServicioAsync(fabrica, s => s.PreviewAsync(req));

        Assert.Contains(preview.Errors, e => e.Contains("ambiguo"));
    }

    [Fact]
    public async Task Sin_Metadatos_Desde_La_Nota_Se_Crea_En_Esa_Nota()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (notaA, _, _) = await SembrarDosNotasAsync(fabrica, "abc12345");

        var req = new CardUpdateRequestDto(
            "Pregunta nueva\n---\nRespuesta nueva",
            new CardUpdateContextDto("note", NoteId: notaA));

        var preview = await ConServicioAsync(fabrica, s => s.PreviewAsync(req));

        Assert.Empty(preview.Errors);
        Assert.Equal(1, preview.Creates);
    }

    [Fact]
    public async Task Sin_Metadatos_Desde_La_Seleccion_Es_Error()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarDosNotasAsync(fabrica, "abc12345");

        var req = new CardUpdateRequestDto(
            "Pregunta sin marcador\n---\nRespuesta",
            new CardUpdateContextDto("selection"));

        var preview = await ConServicioAsync(fabrica, s => s.PreviewAsync(req));

        Assert.Equal(0, preview.Creates);
        Assert.Contains(preview.Errors, e => e.Contains("nota de destino"));
    }

    [Fact]
    public async Task Nueva_De_Crea_En_La_Nota_De_La_Original()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (_, notaB, _) = await SembrarDosNotasAsync(fabrica, "abc12345");

        // Sin nota de destino (selección), pero nueva-de de una tarjeta de la nota B.
        var req = new CardUpdateRequestDto(
            "^nueva-de abc12345\nPregunta partida\n---\nRespuesta",
            new CardUpdateContextDto("selection"));

        var preview = await ConServicioAsync(fabrica, s => s.PreviewAsync(req));

        Assert.Empty(preview.Errors);
        Assert.Equal(1, preview.Creates);
    }

    [Fact]
    public async Task Tarjeta_Sin_Cambios_No_Se_Actualiza()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarDosNotasAsync(fabrica, "abc12345");

        // Misma pregunta/respuesta que la tarjeta sembrada "abc12345".
        var req = new CardUpdateRequestDto(
            "¿Pregunta de B?\n---\nRespuesta de B",
            new CardUpdateContextDto("selection"));

        // El marcador hace falta para apuntar a ella.
        var reqConMarcador = req with { Text = "^abc12345\n" + req.Text };

        var preview = await ConServicioAsync(fabrica, s => s.PreviewAsync(reqConMarcador));

        Assert.Equal(0, preview.Updates);
        Assert.Equal(1, preview.Unchanged);
    }

    // ---------- Siembra ----------

    /// <summary>Dos notas en una materia; la nota B tiene una tarjeta con marcador <paramref name="marcadorB"/>.</summary>
    private static async Task<(Guid NotaA, Guid NotaB, Guid CardEnB)> SembrarDosNotasAsync(
        ChunkerWebApplicationFactory fabrica, string marcadorB)
    {
        var notaA = Guid.NewGuid();
        var notaB = Guid.NewGuid();
        var cardEnB = Guid.Parse($"{marcadorB}-0000-0000-0000-000000000000");
        await fabrica.SeedAsync(db =>
        {
            var materia = Guid.NewGuid();
            var tema = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = Ahora });
            db.Notes.Add(new Note { Id = notaA, TopicId = tema, Title = "[TEST] Nota A", Body = "x", CreatedAt = Ahora });
            db.Notes.Add(new Note { Id = notaB, TopicId = tema, Title = "[TEST] Nota B", Body = "x", CreatedAt = Ahora });
            db.Cards.Add(new Card
            {
                Id = cardEnB, NoteId = notaB, Question = "¿Pregunta de B?", Answer = "Respuesta de B",
                CreatedAt = Ahora, ApprovedAt = Ahora, Schedule = Sm2Scheduler.CreateInitial(cardEnB),
            });
            return Task.CompletedTask;
        });
        return (notaA, notaB, cardEnB);
    }

    private static async Task SembrarAmbiguasAsync(ChunkerWebApplicationFactory fabrica)
    {
        await fabrica.SeedAsync(db =>
        {
            var materia = Guid.NewGuid();
            var tema = Guid.NewGuid();
            var nota = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia amb", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema amb", CreatedAt = Ahora });
            db.Notes.Add(new Note { Id = nota, TopicId = tema, Title = "[TEST] Nota amb", Body = "x", CreatedAt = Ahora });
            foreach (var cola in new[] { "1111", "2222" })
            {
                var id = Guid.Parse($"abc12345-{cola}-0000-0000-000000000000");
                db.Cards.Add(new Card
                {
                    Id = id, NoteId = nota, Question = "P", Answer = "R",
                    CreatedAt = Ahora, Schedule = Sm2Scheduler.CreateInitial(id),
                });
            }
            return Task.CompletedTask;
        });
    }
}
