using System.Net.Http.Json;
using Chunker.Application.DTOs.Cards;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 6.3 (spec ai-tutor-review, "Marcar una tarjeta para revisar", design D6):
/// <c>PUT /api/cards/{id}/review-request</c> pone y quita la marca SIN tocar <c>UpdatedAt</c>;
/// editar la tarjeta cierra la marca por derivación; calificar en el repaso NO toca <c>UpdatedAt</c>.
/// Esquema: <c>Card.ReviewRequestedAt</c> es nullable y nace en null.
/// </summary>
public class CardReviewRequestEndpointTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Una_Tarjeta_Recien_Sembrada_No_Esta_Marcada()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (notaId, cardId) = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var cards = await cliente.GetFromJsonAsync<List<CardDto>>($"/api/notes/{notaId}/cards");

        var card = Assert.Single(cards!);
        Assert.False(card.ReviewRequested);
        Assert.Null(card.ReviewRequestedAt);
    }

    [Fact]
    public async Task Marcar_Pone_La_Marca_Sin_Tocar_UpdatedAt()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (_, cardId) = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var resp = await cliente.PutAsJsonAsync($"/api/cards/{cardId}/review-request", new ReviewRequestFlagDto(true));
        resp.EnsureSuccessStatusCode();
        var dto = (await resp.Content.ReadFromJsonAsync<CardDto>())!;

        Assert.True(dto.ReviewRequested);
        Assert.Null(await UpdatedAtAsync(fabrica, cardId)); // marcar no edita
    }

    [Fact]
    public async Task Desmarcar_Quita_La_Marca()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (_, cardId) = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        await cliente.PutAsJsonAsync($"/api/cards/{cardId}/review-request", new ReviewRequestFlagDto(true));
        var resp = await cliente.PutAsJsonAsync($"/api/cards/{cardId}/review-request", new ReviewRequestFlagDto(false));
        var dto = (await resp.Content.ReadFromJsonAsync<CardDto>())!;

        Assert.False(dto.ReviewRequested);
        Assert.Null(dto.ReviewRequestedAt);
    }

    [Fact]
    public async Task Editar_La_Tarjeta_Cierra_La_Marca()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (notaId, cardId) = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        await cliente.PutAsJsonAsync($"/api/cards/{cardId}/review-request", new ReviewRequestFlagDto(true));
        // Editar el contenido (pone UpdatedAt posterior a la marca).
        var editada = await cliente.PutAsJsonAsync($"/api/cards/{cardId}", new UpdateCardDto("P corregida", "R corregida"));
        var dto = (await editada.Content.ReadFromJsonAsync<CardDto>())!;

        Assert.False(dto.ReviewRequested); // la marca quedó cerrada por derivación
    }

    [Fact]
    public async Task Calificar_En_El_Repaso_No_Toca_UpdatedAt()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (_, cardId) = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        await cliente.PostAsJsonAsync($"/api/cards/{cardId}/review", new ReviewRequestDto("bien"));

        Assert.Null(await UpdatedAtAsync(fabrica, cardId));
    }

    private static async Task<DateTime?> UpdatedAtAsync(ChunkerWebApplicationFactory fabrica, Guid cardId)
    {
        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        return (await db.Cards.AsNoTracking().FirstAsync(c => c.Id == cardId)).UpdatedAt;
    }

    private static async Task<(Guid NotaId, Guid CardId)> SembrarAsync(ChunkerWebApplicationFactory fabrica)
    {
        var notaId = Guid.NewGuid();
        var cardId = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var materia = Guid.NewGuid();
            var tema = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = Ahora });
            db.Notes.Add(new Note { Id = notaId, TopicId = tema, Title = "[TEST] Nota", Body = "x", CreatedAt = Ahora });
            db.Cards.Add(new Card
            {
                Id = cardId, NoteId = notaId, Question = "P", Answer = "R", CreatedAt = Ahora, ApprovedAt = Ahora,
                Schedule = new ReviewSchedule { Id = Guid.NewGuid(), CardId = cardId, Interval = 1, EaseFactor = 2.5, Repetitions = 1, NextReview = Ahora },
            });
            return Task.CompletedTask;
        });
        return (notaId, cardId);
    }
}
