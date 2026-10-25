using System.Net;
using System.Net.Http.Json;
using Chunker.Application.DTOs.Rounds;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 7.3 (spec practice-card-selection, "Practicar de nuevo"): <c>POST /api/rondas/{id}/repetir</c>
/// crea una ronda Selection barajada con las tarjetas vivas de la original y omite las borradas.
/// </summary>
public class RoundRepetirEndpointTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Repetir_Crea_Una_Seleccion_Con_Las_Vivas_Y_Omite_Las_Borradas()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (rondaId, vivas) = await SembrarRondaConUnaBorradaAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var resp = await cliente.PostAsync($"/api/rondas/{rondaId}/repetir", null);

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var nueva = (await resp.Content.ReadFromJsonAsync<RoundDetailDto>())!;
        Assert.Equal("Seleccion", nueva.Mode);
        // Solo las dos vivas (la tercera estaba borrada → su RoundAnswer tenía CardId null).
        Assert.Equal(2, nueva.Items.Count);
        Assert.Equal(vivas.OrderBy(x => x), nueva.Items.Select(i => i.CardId!.Value).OrderBy(x => x));
    }

    private static async Task<(Guid RondaId, List<Guid> Vivas)> SembrarRondaConUnaBorradaAsync(ChunkerWebApplicationFactory fabrica)
    {
        var rondaId = Guid.NewGuid();
        var c1 = Guid.NewGuid();
        var c2 = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var materia = Guid.NewGuid();
            var tema = Guid.NewGuid();
            var nota = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = Ahora });
            db.Notes.Add(new Note { Id = nota, TopicId = tema, Title = "[TEST] Nota", Body = "x", CreatedAt = Ahora });
            db.Cards.Add(new Card { Id = c1, NoteId = nota, Question = "P1", Answer = "R1", CreatedAt = Ahora, Schedule = Sm2Scheduler.CreateInitial(c1) });
            db.Cards.Add(new Card { Id = c2, NoteId = nota, Question = "P2", Answer = "R2", CreatedAt = Ahora, Schedule = Sm2Scheduler.CreateInitial(c2) });

            db.PracticeRounds.Add(new PracticeRound { Id = rondaId, Date = DateOnly.FromDateTime(Ahora), Mode = RoundMode.Selection, CreatedAt = Ahora });
            db.RoundAnswers.Add(new RoundAnswer { Id = Guid.NewGuid(), PracticeRoundId = rondaId, CardId = c1, Order = 0, CreatedAt = Ahora });
            db.RoundAnswers.Add(new RoundAnswer { Id = Guid.NewGuid(), PracticeRoundId = rondaId, CardId = c2, Order = 1, CreatedAt = Ahora });
            // Tarjeta borrada: su respuesta quedó con CardId null (SetNull).
            db.RoundAnswers.Add(new RoundAnswer { Id = Guid.NewGuid(), PracticeRoundId = rondaId, CardId = null, Order = 2, CreatedAt = Ahora });
            return Task.CompletedTask;
        });
        return (rondaId, new List<Guid> { c1, c2 });
    }
}
