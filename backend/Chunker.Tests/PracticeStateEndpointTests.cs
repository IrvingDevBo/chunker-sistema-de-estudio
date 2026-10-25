using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Application.DTOs.Cards;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 7.2 (spec practice-card-selection): <c>GET /api/notes/{id}/cards/practice-state</c> devuelve por
/// tarjeta la pregunta, aprobada/en práctica, las fallas desde la edición, marcada y reportada, SIN la
/// respuesta.
/// </summary>
public class PracticeStateEndpointTests
{
    private static readonly DateTime Base = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Devuelve_Los_Estados_Por_Tarjeta_Sin_La_Respuesta()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (nota, aprobadaConFallas, enPractica) = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var estados = await cliente.GetFromJsonAsync<List<PracticeCardStateDto>>($"/api/notes/{nota}/cards/practice-state");

        var a = Assert.Single(estados!, e => e.CardId == aprobadaConFallas);
        Assert.True(a.Approved);
        Assert.Equal(2, a.FailsSinceEdit);
        Assert.True(a.ReviewRequested);

        var b = Assert.Single(estados!, e => e.CardId == enPractica);
        Assert.False(b.Approved);
        Assert.Equal(0, b.FailsSinceEdit);
    }

    [Fact]
    public async Task La_Respuesta_No_Viaja_En_El_Json()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (nota, _, _) = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var crudo = await cliente.GetStringAsync($"/api/notes/{nota}/cards/practice-state");
        using var doc = JsonDocument.Parse(crudo);
        var primera = doc.RootElement[0];

        Assert.False(primera.TryGetProperty("answer", out _));
        Assert.DoesNotContain("Respuesta secreta", crudo);
    }

    private static async Task<(Guid Nota, Guid AprobadaConFallas, Guid EnPractica)> SembrarAsync(ChunkerWebApplicationFactory fabrica)
    {
        var nota = Guid.NewGuid();
        var aprobada = Guid.NewGuid();
        var practica = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var materia = Guid.NewGuid();
            var tema = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Base });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = Base });
            db.Notes.Add(new Note { Id = nota, TopicId = tema, Title = "[TEST] Nota", Body = "x", CreatedAt = Base });
            db.Cards.Add(new Card { Id = aprobada, NoteId = nota, Question = "P aprobada", Answer = "Respuesta secreta", CreatedAt = Base, ApprovedAt = Base, ReviewRequestedAt = Base.AddDays(5), Schedule = Sm2Scheduler.CreateInitial(aprobada) });
            db.Cards.Add(new Card { Id = practica, NoteId = nota, Question = "P practica", Answer = "Respuesta secreta", CreatedAt = Base, Schedule = Sm2Scheduler.CreateInitial(practica) });

            var ronda = Guid.NewGuid();
            db.PracticeRounds.Add(new PracticeRound { Id = ronda, Date = DateOnly.FromDateTime(Base), Mode = RoundMode.ByTopic, CreatedAt = Base });
            var orden = 0;
            foreach (var cuando in new[] { Base.AddDays(1), Base.AddDays(2) })
                db.RoundAnswers.Add(new RoundAnswer { Id = Guid.NewGuid(), PracticeRoundId = ronda, CardId = aprobada, Order = orden++, MyAnswer = "mal", Result = RoundResult.Missed, CreatedAt = cuando });
            return Task.CompletedTask;
        });
        return (nota, aprobada, practica);
    }
}
