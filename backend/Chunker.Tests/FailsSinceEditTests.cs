using Chunker.Application.Interfaces;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Change flujos-diarios-completos, tarea 2.1 (spec review-session / ai-tutor-review, D2): una "falla" es un
/// "fallé" de ronda O un "otraVez" del repaso, posterior a la última edición de la tarjeta (o a su creación).
/// Un "bien" no cuenta.
/// </summary>
public class FailsSinceEditTests
{
    private static readonly DateTime Base = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Suma_Otra_Vez_Del_Repaso_Y_Fallas_De_Ronda()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var card = Guid.NewGuid();
        await SembrarAsync(fabrica, card, cardUpdatedAt: null,
            otraVezEn: new[] { Base.AddDays(1), Base.AddDays(2) }, bienEn: Array.Empty<DateTime>(),
            fallasRondaEn: new[] { Base.AddDays(3) });

        var fallas = await ConsultarAsync(fabrica, 3);

        var fila = Assert.Single(fallas, f => f.CardId == card);
        Assert.Equal(3, fila.MissedSinceEdit);
    }

    [Fact]
    public async Task Editar_La_Tarjeta_Reinicia_La_Cuenta()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var card = Guid.NewGuid();
        // 3 fallas (2 repaso + 1 ronda) ANTES de editar y 1 "otraVez" DESPUÉS: con umbral 3, no aparece.
        await SembrarAsync(fabrica, card, cardUpdatedAt: Base.AddDays(10),
            otraVezEn: new[] { Base.AddDays(1), Base.AddDays(2), Base.AddDays(11) }, bienEn: Array.Empty<DateTime>(),
            fallasRondaEn: new[] { Base.AddDays(3) });

        var fallas = await ConsultarAsync(fabrica, 3);

        Assert.DoesNotContain(fallas, f => f.CardId == card);
    }

    [Fact]
    public async Task Un_Bien_Del_Repaso_No_Cuenta_Como_Falla()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var card = Guid.NewGuid();
        await SembrarAsync(fabrica, card, cardUpdatedAt: null,
            otraVezEn: new[] { Base.AddDays(1), Base.AddDays(2) }, bienEn: new[] { Base.AddDays(3) },
            fallasRondaEn: Array.Empty<DateTime>());

        var fallas = await ConsultarAsync(fabrica, 3);

        Assert.DoesNotContain(fallas, f => f.CardId == card);
    }

    private static async Task<List<CardFailCount>> ConsultarAsync(ChunkerWebApplicationFactory fabrica, int umbral)
    {
        await fabrica.SeedAsync(_ => Task.CompletedTask); // fuerza el arranque del host y la migración
        using var scope = fabrica.Services.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IStudyRepository>();
        return await repo.GetCardsFailedSinceEditAsync(umbral);
    }

    private static async Task SembrarAsync(
        ChunkerWebApplicationFactory fabrica, Guid cardId, DateTime? cardUpdatedAt,
        DateTime[] otraVezEn, DateTime[] bienEn, DateTime[] fallasRondaEn)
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
            foreach (var cuando in otraVezEn)
                db.ReviewLogs.Add(new ReviewLog { Id = Guid.NewGuid(), CardId = cardId, Date = cuando, Grade = Sm2Scheduler.Serialize(Grade.Again) });
            foreach (var cuando in bienEn)
                db.ReviewLogs.Add(new ReviewLog { Id = Guid.NewGuid(), CardId = cardId, Date = cuando, Grade = Sm2Scheduler.Serialize(Grade.Good) });

            var ronda = Guid.NewGuid();
            db.PracticeRounds.Add(new PracticeRound
            {
                Id = ronda, Date = DateOnly.FromDateTime(Base), Mode = RoundMode.ByTopic, CreatedAt = Base,
            });
            var orden = 0;
            foreach (var cuando in fallasRondaEn)
                db.RoundAnswers.Add(new RoundAnswer
                {
                    Id = Guid.NewGuid(), PracticeRoundId = ronda, CardId = cardId, Order = orden++,
                    MyAnswer = "mal", Result = RoundResult.Missed, CreatedAt = cuando,
                });
            return Task.CompletedTask;
        });
    }
}
