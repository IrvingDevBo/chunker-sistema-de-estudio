using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Change flujos-diarios-completos, tarea 4.1 (spec subject-study-ui, D6): <c>GET /api/reviews/due?limit=N</c>
/// recorta la cola ya barajada a N tarjetas. Sin <c>limit</c>, o con <c>limit=0</c>, devuelve todas.
/// </summary>
public class DueLimitTests
{
    private static readonly DateTime Base = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Con_Limit_20_Y_45_Vencidas_Devuelve_20()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarVencidasAsync(fabrica, 45);

        Assert.Equal(20, await ContarAsync(fabrica, "/api/reviews/due?limit=20"));
    }

    [Fact]
    public async Task Sin_Limit_Devuelve_Las_45()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarVencidasAsync(fabrica, 45);

        Assert.Equal(45, await ContarAsync(fabrica, "/api/reviews/due"));
    }

    [Fact]
    public async Task Limit_Cero_Se_Ignora()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarVencidasAsync(fabrica, 45);

        Assert.Equal(45, await ContarAsync(fabrica, "/api/reviews/due?limit=0"));
    }

    private static async Task<int> ContarAsync(ChunkerWebApplicationFactory fabrica, string url)
    {
        var cliente = fabrica.CreateClient();
        var r = await cliente.GetAsync(url);
        r.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
        return json.RootElement.GetArrayLength();
    }

    private static async Task SembrarVencidasAsync(ChunkerWebApplicationFactory fabrica, int n)
    {
        await fabrica.SeedAsync(db =>
        {
            var materia = Guid.NewGuid();
            var tema = Guid.NewGuid();
            var nota = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Base });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = Base });
            db.Notes.Add(new Note { Id = nota, TopicId = tema, Title = "[TEST] Nota", Body = "x", CreatedAt = Base });
            for (var i = 0; i < n; i++)
            {
                var id = Guid.NewGuid();
                var agenda = Sm2Scheduler.CreateInitial(id);
                agenda.NextReview = Base;
                db.Cards.Add(new Card
                {
                    Id = id, NoteId = nota, Question = $"¿P{i}?", Answer = "R", CreatedAt = Base, ApprovedAt = Base,
                    Schedule = agenda,
                });
            }
            return Task.CompletedTask;
        });
    }
}
