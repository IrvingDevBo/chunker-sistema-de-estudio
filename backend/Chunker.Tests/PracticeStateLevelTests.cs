using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Application.DTOs.Cards;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Change flujos-diarios-completos, tarea 6.3 (spec practice-card-selection, D5): el estado por tarjeta trae su
/// nivel y sus datos (aciertos, días distintos, último acierto, próximo repaso), por nota y por tema. Ninguna
/// respuesta incluye la respuesta de la tarjeta.
/// </summary>
public class PracticeStateLevelTests
{
    private static readonly DateTime Base = new(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Por_Nota_Trae_Nivel_Y_Datos_De_Los_Aciertos()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(fabrica);

        var estados = await fabrica.CreateClient()
            .GetFromJsonAsync<List<PracticeCardStateDto>>($"/api/notes/{d.Nota1}/cards/practice-state");

        var recordada = Assert.Single(estados!, e => e.CardId == d.Recordada);
        Assert.Equal("Remembered", recordada.Level);
        Assert.Equal(3, recordada.HitsSinceEdit);
        Assert.Equal(3, recordada.DistinctHitDays);
        Assert.NotNull(recordada.LastHitAt);
        Assert.NotNull(recordada.NextReview);
        Assert.Equal("Unpracticed", Assert.Single(estados!, e => e.CardId == d.SinPracticar).Level);
    }

    [Fact]
    public async Task Por_Tema_Trae_Las_Tarjetas_De_Todas_Las_Notas()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(fabrica);

        var estados = await fabrica.CreateClient()
            .GetFromJsonAsync<List<PracticeCardStateDto>>($"/api/topics/{d.Tema}/cards/practice-state");

        Assert.Equal(new[] { d.Recordada, d.SinPracticar, d.Vencida }.OrderBy(x => x), estados!.Select(e => e.CardId).OrderBy(x => x));
        Assert.Equal("Due", Assert.Single(estados!, e => e.CardId == d.Vencida).Level);
    }

    [Fact]
    public async Task Un_Tema_Inexistente_Da_404()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarAsync(fabrica);

        var r = await fabrica.CreateClient().GetAsync($"/api/topics/{Guid.NewGuid()}/cards/practice-state");

        Assert.Equal(HttpStatusCode.NotFound, r.StatusCode);
    }

    [Fact]
    public async Task Ninguna_Respuesta_Incluye_La_Respuesta_De_La_Tarjeta()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var porNota = await cliente.GetStringAsync($"/api/notes/{d.Nota1}/cards/practice-state");
        var porTema = await cliente.GetStringAsync($"/api/topics/{d.Tema}/cards/practice-state");

        foreach (var crudo in new[] { porNota, porTema })
        {
            using var doc = JsonDocument.Parse(crudo);
            Assert.False(doc.RootElement[0].TryGetProperty("answer", out _));
            Assert.DoesNotContain("Respuesta secreta", crudo);
        }
    }

    private record Datos(Guid Tema, Guid Nota1, Guid Recordada, Guid SinPracticar, Guid Vencida);

    private static async Task<Datos> SembrarAsync(ChunkerWebApplicationFactory fabrica)
    {
        var d = new Datos(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        var nota2 = Guid.NewGuid();
        var ahora = DateTime.UtcNow;
        await fabrica.SeedAsync(db =>
        {
            var materia = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Base });
            db.Topics.Add(new Topic { Id = d.Tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = Base });
            db.Notes.Add(new Note { Id = d.Nota1, TopicId = d.Tema, Title = "[TEST] Nota 1", Body = "x", CreatedAt = Base });
            db.Notes.Add(new Note { Id = nota2, TopicId = d.Tema, Title = "[TEST] Nota 2", Body = "x", CreatedAt = Base });

            Card Tarjeta(Guid id, Guid nota, DateTime? aprobada, DateTime proximo)
            {
                var agenda = Sm2Scheduler.CreateInitial(id);
                agenda.NextReview = proximo;
                return new Card { Id = id, NoteId = nota, Question = "¿P?", Answer = "Respuesta secreta", CreatedAt = Base, ApprovedAt = aprobada, Schedule = agenda };
            }
            // En práctica con 3 aciertos en 3 días distintos (repaso "bien", ronda correcta, repaso "facil").
            db.Cards.Add(Tarjeta(d.Recordada, d.Nota1, null, ahora.AddDays(10)));
            db.ReviewLogs.Add(new ReviewLog { Id = Guid.NewGuid(), CardId = d.Recordada, Date = ahora.AddDays(-5), Grade = Sm2Scheduler.Serialize(Grade.Good) });
            db.ReviewLogs.Add(new ReviewLog { Id = Guid.NewGuid(), CardId = d.Recordada, Date = ahora.AddDays(-3), Grade = Sm2Scheduler.Serialize(Grade.Easy) });
            var ronda = Guid.NewGuid();
            db.PracticeRounds.Add(new PracticeRound { Id = ronda, Date = DateOnly.FromDateTime(Base), Mode = RoundMode.ByTopic, CreatedAt = Base });
            db.RoundAnswers.Add(new RoundAnswer
            {
                Id = Guid.NewGuid(), PracticeRoundId = ronda, CardId = d.Recordada, Order = 0, MyAnswer = "bien",
                Result = RoundResult.Correct, CreatedAt = ahora.AddDays(-4),
            });
            db.Cards.Add(Tarjeta(d.SinPracticar, d.Nota1, null, ahora.AddDays(10)));
            // Aprobada y vencida, en la otra nota del tema.
            db.Cards.Add(Tarjeta(d.Vencida, nota2, Base, ahora.AddHours(-2)));
            return Task.CompletedTask;
        });
        return d;
    }
}
