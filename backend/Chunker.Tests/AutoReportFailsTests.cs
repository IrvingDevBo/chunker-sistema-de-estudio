using System.Net.Http.Json;
using Chunker.Application.DTOs.Study;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 6.4 (spec ai-tutor-review, "Autoreporte a las 3 fallas"): una tarjeta con 3 "fallé" desde su
/// última edición entra al panel de reportadas con <c>FailedThreeTimes</c>; las fallas anteriores a una
/// edición no cuentan. La fecha de la respuesta usada es <c>RoundAnswer.CreatedAt</c> (= fecha de la ronda).
/// </summary>
public class AutoReportFailsTests
{
    private static readonly DateTime Base = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Tres_Fallas_Desde_La_Edicion_Suman_La_Tarjeta_Al_Panel()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var card = Guid.NewGuid();
        await SembrarAsync(fabrica, card, cardUpdatedAt: null, fallasEn: new[] { Base.AddDays(1), Base.AddDays(2), Base.AddDays(3) });
        var cliente = fabrica.CreateClient();

        var panel = await cliente.GetFromJsonAsync<List<ReportedCardDto>>("/api/study/tarjetas-reportadas");

        var reportada = Assert.Single(panel!, r => r.CardId == card);
        Assert.True(reportada.FailedThreeTimes);
    }

    [Fact]
    public async Task Fallas_Anteriores_A_Una_Edicion_No_Cuentan()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var card = Guid.NewGuid();
        // 3 fallas ANTES, y la tarjeta se editó DESPUÉS: no debe aparecer por fallas.
        await SembrarAsync(fabrica, card, cardUpdatedAt: Base.AddDays(10),
            fallasEn: new[] { Base.AddDays(1), Base.AddDays(2), Base.AddDays(3) });
        var cliente = fabrica.CreateClient();

        var panel = await cliente.GetFromJsonAsync<List<ReportedCardDto>>("/api/study/tarjetas-reportadas");

        Assert.DoesNotContain(panel!, r => r.CardId == card);
    }

    private static async Task SembrarAsync(
        ChunkerWebApplicationFactory fabrica, Guid cardId, DateTime? cardUpdatedAt, DateTime[] fallasEn)
    {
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
                Id = cardId, NoteId = nota, Question = "¿P?", Answer = "R", CreatedAt = Base, UpdatedAt = cardUpdatedAt,
                ApprovedAt = Base, Schedule = Sm2Scheduler.CreateInitial(cardId),
            });
            var ronda = Guid.NewGuid();
            db.PracticeRounds.Add(new PracticeRound
            {
                Id = ronda, Date = DateOnly.FromDateTime(Base), Mode = RoundMode.ByTopic, CreatedAt = Base,
            });
            var orden = 0;
            foreach (var cuando in fallasEn)
            {
                db.RoundAnswers.Add(new RoundAnswer
                {
                    Id = Guid.NewGuid(), PracticeRoundId = ronda, CardId = cardId, Order = orden++,
                    MyAnswer = "mal", Result = RoundResult.Missed, CreatedAt = cuando,
                });
            }
            return Task.CompletedTask;
        });
    }
}
