using System.Net;
using System.Net.Http.Json;
using Chunker.Application.DTOs.Rounds;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Change otra-ronda-sin-repetir, tarea 2.1 (spec practice-card-selection, "Excluir tarjetas al crear
/// una ronda por temas"): <c>POST /api/rondas</c> acepta <c>ExcludeCardIds</c>; las excluidas no entran,
/// el resto sale en el orden de prioridad de siempre, y si no queda ninguna responde 409.
/// </summary>
public class RoundExcludeCardsEndpointTests
{
    private static readonly DateTime Base = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    // Siembra un tema con N tarjetas SIN vencer, con NextReview creciente: la cola (orden SM-2) es
    // exactamente el orden de siembra. Devuelve los ids en ese orden.
    private static async Task<(Guid TopicId, List<Guid> Cards)> SembrarTemaAsync(
        ChunkerWebApplicationFactory fabrica, int cantidad, Guid? materiaId = null, string nombre = "[TEST] Tema")
    {
        var topicId = Guid.NewGuid();
        var cards = new List<Guid>();
        await fabrica.SeedAsync(db =>
        {
            var materia = materiaId ?? Guid.NewGuid();
            if (materiaId is null)
                db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Base });
            db.Topics.Add(new Topic { Id = topicId, SubjectId = materia, Name = nombre, CreatedAt = Base });
            var noteId = Guid.NewGuid();
            db.Notes.Add(new Note { Id = noteId, TopicId = topicId, Title = "[TEST] Nota", Body = "x", CreatedAt = Base });
            for (var i = 0; i < cantidad; i++)
            {
                var id = Guid.NewGuid();
                cards.Add(id);
                db.Cards.Add(new Card
                {
                    Id = id, NoteId = noteId, Question = $"P{i}", Answer = $"R{i}", CreatedAt = Base,
                    Schedule = new ReviewSchedule
                    {
                        Id = Guid.NewGuid(), CardId = id, Interval = 30, EaseFactor = 2.5, Repetitions = 4,
                        NextReview = DateTime.UtcNow.AddDays(30).AddMinutes(i)
                    }
                });
            }
            return Task.CompletedTask;
        });
        return (topicId, cards);
    }

    private static async Task<RoundDetailDto> CrearAsync(HttpClient c, CreateRoundDto dto)
    {
        var resp = await c.PostAsJsonAsync("/api/rondas", dto);
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        return (await resp.Content.ReadFromJsonAsync<RoundDetailDto>())!;
    }

    [Fact]
    public async Task Sin_Exclusion_La_Ronda_Son_Las_Primeras_De_La_Cola()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (tema, cards) = await SembrarTemaAsync(fabrica, 25);

        var ronda = await CrearAsync(fabrica.CreateClient(), new CreateRoundDto(new() { tema }, Size: 10));

        Assert.Equal(cards.Take(10), ronda.Items.Select(i => i.CardId!.Value));
    }

    [Fact]
    public async Task Excluir_Las_Primeras_10_Trae_Las_10_Siguientes_En_El_Mismo_Orden()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (tema, cards) = await SembrarTemaAsync(fabrica, 25);

        var ronda = await CrearAsync(fabrica.CreateClient(),
            new CreateRoundDto(new() { tema }, Size: 10, ExcludeCardIds: cards.Take(10).ToList()));

        Assert.Equal(cards.Skip(10).Take(10), ronda.Items.Select(i => i.CardId!.Value));
    }

    [Fact]
    public async Task Excluir_20_De_25_Deja_Una_Ronda_De_5()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (tema, cards) = await SembrarTemaAsync(fabrica, 25);

        var ronda = await CrearAsync(fabrica.CreateClient(),
            new CreateRoundDto(new() { tema }, Size: 10, ExcludeCardIds: cards.Take(20).ToList()));

        Assert.Equal(cards.Skip(20), ronda.Items.Select(i => i.CardId!.Value));
    }

    [Fact]
    public async Task Excluir_Todas_Responde_409_Y_No_Crea_Ronda()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (tema, cards) = await SembrarTemaAsync(fabrica, 25);
        var cliente = fabrica.CreateClient();

        var resp = await cliente.PostAsJsonAsync("/api/rondas",
            new CreateRoundDto(new() { tema }, Size: 10, ExcludeCardIds: cards));

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        Assert.Contains("Ya recorriste todas las tarjetas de estos temas.", await resp.Content.ReadAsStringAsync());

        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        Assert.Empty(db.PracticeRounds);
    }

    [Fact]
    public async Task Dos_Temas_Con_Exclusion_Siguen_Intercalando()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (t1, c1) = await SembrarTemaAsync(fabrica, 7, nombre: "[TEST] Tema A");
        var (t2, c2) = await SembrarTemaAsync(fabrica, 7, nombre: "[TEST] Tema B");

        // Se excluyen 2 de cada tema; el round-robin sigue alternando A, B, A, B…
        var excluidas = c1.Take(2).Concat(c2.Take(2)).ToList();
        var ronda = await CrearAsync(fabrica.CreateClient(),
            new CreateRoundDto(new() { t1, t2 }, Size: 10, ExcludeCardIds: excluidas));

        var esperado = Enumerable.Range(2, 5).SelectMany(i => new[] { c1[i], c2[i] }).ToList();
        Assert.Equal(esperado, ronda.Items.Select(i => i.CardId!.Value));
    }
}
