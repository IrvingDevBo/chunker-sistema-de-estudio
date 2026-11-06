using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Change flujos-diarios-completos, tarea 2.7 (spec review-session, D1): "Deshacer" la última calificación.
/// La respuesta de calificar trae <c>reviewLogId</c> y <c>previousSchedule</c>; <c>POST /cards/{id}/review/undo</c>
/// restaura los 5 campos de la agenda y borra el log. 409 si el log no es el último de la tarjeta, si pasaron
/// más de 60 s o si pertenece a otra tarjeta.
/// </summary>
public class UndoReviewTests
{
    private static readonly DateTime Base = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime ProximoOriginal = new(2026, 10, 5, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Calificar_Devuelve_El_Log_Y_La_Agenda_Previa()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var card = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var json = await CalificarAsync(cliente, card, "facil");

        Assert.NotEqual(Guid.Empty, json.GetProperty("reviewLogId").GetGuid());
        var previa = json.GetProperty("previousSchedule");
        Assert.Equal(3, previa.GetProperty("interval").GetInt32());
        Assert.Equal(2.5, previa.GetProperty("easeFactor").GetDouble());
        Assert.Equal(2, previa.GetProperty("repetitions").GetInt32());
        Assert.Equal(ProximoOriginal, previa.GetProperty("nextReview").GetDateTime().ToUniversalTime());
        Assert.Equal("bien", previa.GetProperty("lastResult").GetString());
    }

    [Fact]
    public async Task Deshacer_Restaura_Los_Cinco_Campos_Y_Borra_El_Log()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var card = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();
        var calificada = await CalificarAsync(cliente, card, "facil");

        var respuesta = await cliente.PostAsJsonAsync($"/api/cards/{card}/review/undo", new
        {
            reviewLogId = calificada.GetProperty("reviewLogId").GetGuid(),
            previous = calificada.GetProperty("previousSchedule"),
        });

        respuesta.EnsureSuccessStatusCode();
        var restaurada = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(3, restaurada.GetProperty("interval").GetInt32());
        Assert.Equal(2.5, restaurada.GetProperty("easeFactor").GetDouble());
        Assert.Equal(2, restaurada.GetProperty("repetitions").GetInt32());
        Assert.Equal("bien", restaurada.GetProperty("lastResult").GetString());
        Assert.Equal(ProximoOriginal, restaurada.GetProperty("nextReview").GetDateTime().ToUniversalTime());
        Assert.Equal(0, await ContarLogsAsync(fabrica, card));
    }

    [Fact]
    public async Task Un_Log_Que_No_Es_El_Ultimo_Da_409()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var card = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();
        var primera = await CalificarAsync(cliente, card, "bien");
        await CalificarAsync(cliente, card, "bien"); // el primero ya no es el último

        var respuesta = await DeshacerAsync(cliente, card, primera);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    [Fact]
    public async Task Un_Log_De_Hace_Mas_De_60_Segundos_Da_409()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var card = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();
        var calificada = await CalificarAsync(cliente, card, "bien");
        var logId = calificada.GetProperty("reviewLogId").GetGuid();
        await fabrica.SeedAsync(async db =>
        {
            var log = await db.ReviewLogs.SingleAsync(l => l.Id == logId);
            log.Date = DateTime.UtcNow.AddSeconds(-61);
        });

        var respuesta = await DeshacerAsync(cliente, card, calificada);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    [Fact]
    public async Task Un_Log_De_Otra_Tarjeta_Da_409()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var a = await SembrarAsync(fabrica);
        var b = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();
        var deB = await CalificarAsync(cliente, b, "bien");

        var respuesta = await DeshacerAsync(cliente, a, deB);

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
    }

    private static async Task<JsonElement> CalificarAsync(HttpClient cliente, Guid card, string grado)
    {
        var r = await cliente.PostAsJsonAsync($"/api/cards/{card}/review", new { grade = grado });
        r.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.Clone();
    }

    private static Task<HttpResponseMessage> DeshacerAsync(HttpClient cliente, Guid card, JsonElement calificada) =>
        cliente.PostAsJsonAsync($"/api/cards/{card}/review/undo", new
        {
            reviewLogId = calificada.GetProperty("reviewLogId").GetGuid(),
            previous = calificada.GetProperty("previousSchedule"),
        });

    private static async Task<int> ContarLogsAsync(ChunkerWebApplicationFactory fabrica, Guid card)
    {
        var n = 0;
        await fabrica.SeedAsync(async db => n = await db.ReviewLogs.CountAsync(l => l.CardId == card));
        return n;
    }

    private static async Task<Guid> SembrarAsync(ChunkerWebApplicationFactory fabrica)
    {
        var cardId = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var materia = Guid.NewGuid();
            var tema = Guid.NewGuid();
            var nota = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Base });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = Base });
            db.Notes.Add(new Note { Id = nota, TopicId = tema, Title = "[TEST] Nota", Body = "x", CreatedAt = Base });
            db.Cards.Add(new Card
            {
                Id = cardId, NoteId = nota, Question = "¿P?", Answer = "R", CreatedAt = Base, ApprovedAt = Base,
                Schedule = new ReviewSchedule
                {
                    Id = Guid.NewGuid(), CardId = cardId, Interval = 3, EaseFactor = 2.5, Repetitions = 2,
                    NextReview = ProximoOriginal, LastResult = "bien",
                },
            });
            return Task.CompletedTask;
        });
        return cardId;
    }
}
