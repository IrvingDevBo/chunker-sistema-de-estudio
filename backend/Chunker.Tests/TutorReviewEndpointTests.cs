using System.Net;
using System.Net.Http.Json;
using Chunker.Application.DTOs.Notes;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 6.2 (spec ai-tutor-review): <c>GET /api/notes/{id}/tutor-review</c> arma el prompt de la nota
/// (su Recurso y sus tarjetas con marcador) y <c>POST /api/tutor-review { cardIds }</c> arma el de una
/// selección con SOLO los recursos de las notas implicadas.
/// </summary>
public class TutorReviewEndpointTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Get_Nota_Devuelve_El_Prompt_Con_Su_Recurso_Y_Sus_Tarjetas()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (notaA, _, cardA) = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var dto = await cliente.GetFromJsonAsync<TutorReviewDto>($"/api/notes/{notaA}/tutor-review");

        Assert.NotNull(dto);
        Assert.Contains("[TEST] Recurso de A", dto!.Prompt);
        Assert.Contains($"^{cardA.ToString("N")[..8]}", dto.Prompt);
    }

    [Fact]
    public async Task Post_Seleccion_Incluye_Solo_Los_Recursos_De_Las_Notas_Implicadas()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (_, notaB, _) = await SembrarAsync(fabrica);
        var cardB = await TarjetaDeAsync(fabrica, notaB);
        var cliente = fabrica.CreateClient();

        var resp = await cliente.PostAsJsonAsync("/api/tutor-review", new TutorReviewRequestDto(new() { cardB }));

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var dto = (await resp.Content.ReadFromJsonAsync<TutorReviewDto>())!;
        // Solo el recurso de la nota B (la de la tarjeta seleccionada), no el de A.
        Assert.Contains("[TEST] Recurso de B", dto.Prompt);
        Assert.DoesNotContain("[TEST] Recurso de A", dto.Prompt);
    }

    private static async Task<Guid> TarjetaDeAsync(ChunkerWebApplicationFactory fabrica, Guid notaB)
    {
        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Chunker.Infrastructure.Persistence.ChunkerDbContext>();
        return (await db.Cards.FirstAsync(c => c.NoteId == notaB)).Id;
    }

    private static async Task<(Guid NotaA, Guid NotaB, Guid CardA)> SembrarAsync(ChunkerWebApplicationFactory fabrica)
    {
        var notaA = Guid.NewGuid();
        var notaB = Guid.NewGuid();
        var cardA = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var materia = Guid.NewGuid();
            var tema = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = Ahora });
            db.Notes.Add(new Note { Id = notaA, TopicId = tema, Title = "[TEST] Nota A", Body = "x", CreatedAt = Ahora, Resource = "[TEST] Recurso de A" });
            db.Notes.Add(new Note { Id = notaB, TopicId = tema, Title = "[TEST] Nota B", Body = "x", CreatedAt = Ahora, Resource = "[TEST] Recurso de B" });
            db.Cards.Add(new Card { Id = cardA, NoteId = notaA, Question = "¿P de A?", Answer = "R de A", CreatedAt = Ahora, Schedule = Sm2Scheduler.CreateInitial(cardA) });
            var cardB = Guid.NewGuid();
            db.Cards.Add(new Card { Id = cardB, NoteId = notaB, Question = "¿P de B?", Answer = "R de B", CreatedAt = Ahora, Schedule = Sm2Scheduler.CreateInitial(cardB) });
            return Task.CompletedTask;
        });
        return (notaA, notaB, cardA);
    }
}
