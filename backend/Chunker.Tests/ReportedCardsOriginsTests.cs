using System.Net.Http.Json;
using Chunker.Application.DTOs.Study;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Change flujos-diarios-completos, tarea 2.3 (spec ai-tutor-review, D3): el panel de reportadas suma las
/// tarjetas con la marca "revisar" abierta y cada fila trae sus orígenes ("Round", "ReviewFlag", "Fails"),
/// sin duplicados y en ese orden. Editar la tarjeta cierra la marca.
/// </summary>
public class ReportedCardsOriginsTests
{
    private static readonly DateTime Base = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Marca_Revisar_Abierta_Aparece_Con_Origen_ReviewFlag()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var card = Guid.NewGuid();
        await SembrarAsync(fabrica, card, revisarEn: Base.AddDays(1), cardUpdatedAt: null,
            marcaRondaEn: null, fallasEn: Array.Empty<DateTime>());

        var fila = Assert.Single(await PanelAsync(fabrica), r => r.CardId == card);

        Assert.Equal(new[] { "ReviewFlag" }, fila.Origins);
    }

    [Fact]
    public async Task Marca_Revisar_Y_Tres_Fallas_Son_Una_Sola_Fila_Con_Dos_Origenes()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var card = Guid.NewGuid();
        await SembrarAsync(fabrica, card, revisarEn: Base.AddDays(1), cardUpdatedAt: null,
            marcaRondaEn: null, fallasEn: new[] { Base.AddDays(2), Base.AddDays(3), Base.AddDays(4) });

        var fila = Assert.Single(await PanelAsync(fabrica), r => r.CardId == card);

        Assert.Equal(new[] { "ReviewFlag", "Fails" }, fila.Origins);
    }

    [Fact]
    public async Task Marca_De_Ronda_Y_Marca_Revisar_Dan_Round_Y_ReviewFlag_En_Ese_Orden()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var card = Guid.NewGuid();
        await SembrarAsync(fabrica, card, revisarEn: Base.AddDays(2), cardUpdatedAt: null,
            marcaRondaEn: Base.AddDays(1), fallasEn: Array.Empty<DateTime>());

        var fila = Assert.Single(await PanelAsync(fabrica), r => r.CardId == card);

        Assert.Equal(new[] { "Round", "ReviewFlag" }, fila.Origins);
    }

    [Fact]
    public async Task Editar_La_Tarjeta_Cierra_La_Marca_Revisar()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var card = Guid.NewGuid();
        await SembrarAsync(fabrica, card, revisarEn: Base.AddDays(1), cardUpdatedAt: Base.AddDays(5),
            marcaRondaEn: null, fallasEn: Array.Empty<DateTime>());

        Assert.DoesNotContain(await PanelAsync(fabrica), r => r.CardId == card);
    }

    private static async Task<List<ReportedCardDto>> PanelAsync(ChunkerWebApplicationFactory fabrica)
    {
        var cliente = fabrica.CreateClient();
        return (await cliente.GetFromJsonAsync<List<ReportedCardDto>>("/api/study/tarjetas-reportadas"))!;
    }

    private static async Task SembrarAsync(
        ChunkerWebApplicationFactory fabrica, Guid cardId, DateTime? revisarEn, DateTime? cardUpdatedAt,
        DateTime? marcaRondaEn, DateTime[] fallasEn)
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
                ReviewRequestedAt = revisarEn, ApprovedAt = Base, Schedule = Sm2Scheduler.CreateInitial(cardId),
            });
            var ronda = Guid.NewGuid();
            db.PracticeRounds.Add(new PracticeRound
            {
                Id = ronda, Date = DateOnly.FromDateTime(Base), Mode = RoundMode.ByTopic, CreatedAt = Base,
            });
            var orden = 0;
            if (marcaRondaEn is not null)
                db.RoundAnswers.Add(new RoundAnswer
                {
                    Id = Guid.NewGuid(), PracticeRoundId = ronda, CardId = cardId, Order = orden++,
                    MyAnswer = "x", Result = RoundResult.Correct, QuestionFlagged = true,
                    FlaggedAt = marcaRondaEn, CreatedAt = marcaRondaEn.Value,
                });
            foreach (var cuando in fallasEn)
                db.RoundAnswers.Add(new RoundAnswer
                {
                    Id = Guid.NewGuid(), PracticeRoundId = ronda, CardId = cardId, Order = orden++,
                    MyAnswer = "mal", Result = RoundResult.Missed, CreatedAt = cuando,
                });
            return Task.CompletedTask;
        });
    }
}
