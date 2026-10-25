using System.Net;
using System.Net.Http.Json;
using Chunker.Application.DTOs.Rounds;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 7.1 (spec practice-card-selection): crear una ronda con <c>CardIds</c> arma una ronda
/// Selection con EXACTAMENTE esas tarjetas (aprobadas o no), persistida como "Seleccion", que deriva
/// sus temas y NO toca la agenda de repaso.
/// </summary>
public class RoundSelectionEndpointTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Proximo = new(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task CardIds_Crea_Una_Ronda_Seleccion_Con_Esas_Tarjetas_Sin_Tocar_La_Agenda()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (c1, c2) = await SembrarDosTemasAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var resp = await cliente.PostAsJsonAsync("/api/rondas",
            new CreateRoundDto(new List<Guid>(), Turbo: false, Size: 15, CardIds: new() { c1, c2 }));

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var ronda = (await resp.Content.ReadFromJsonAsync<RoundDetailDto>())!;
        Assert.Equal("Seleccion", ronda.Mode);
        Assert.Equal(2, ronda.Items.Count);
        Assert.Equal(new[] { c1, c2 }.OrderBy(x => x), ronda.Items.Select(i => i.CardId!.Value).OrderBy(x => x));
        // Temas derivados de las tarjetas (dos temas distintos).
        Assert.Equal(2, ronda.Topics.Count);

        // La agenda no se tocó.
        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        var agenda = await db.ReviewSchedules.AsNoTracking().FirstAsync(s => s.CardId == c1);
        Assert.Equal(Proximo, agenda.NextReview);
    }

    [Fact]
    public async Task Persiste_Como_Seleccion_En_La_Base()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (c1, _) = await SembrarDosTemasAsync(fabrica);
        var cliente = fabrica.CreateClient();

        await cliente.PostAsJsonAsync("/api/rondas",
            new CreateRoundDto(new List<Guid>(), CardIds: new() { c1 }));

        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        // El valor congelado en la columna es "Seleccion".
        var modo = await db.Database
            .SqlQuery<string>($"SELECT Modo AS Value FROM RondasPractica LIMIT 1")
            .FirstAsync();
        Assert.Equal("Seleccion", modo);
    }

    private static async Task<(Guid C1, Guid C2)> SembrarDosTemasAsync(ChunkerWebApplicationFactory fabrica)
    {
        var c1 = Guid.NewGuid();
        var c2 = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var materia = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Ahora });
            var t1 = Guid.NewGuid();
            var t2 = Guid.NewGuid();
            db.Topics.Add(new Topic { Id = t1, SubjectId = materia, Name = "[TEST] Tema 1", CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = t2, SubjectId = materia, Name = "[TEST] Tema 2", CreatedAt = Ahora });
            var n1 = Guid.NewGuid();
            var n2 = Guid.NewGuid();
            db.Notes.Add(new Note { Id = n1, TopicId = t1, Title = "[TEST] N1", Body = "x", CreatedAt = Ahora });
            db.Notes.Add(new Note { Id = n2, TopicId = t2, Title = "[TEST] N2", Body = "x", CreatedAt = Ahora });
            // Una aprobada, una en práctica: la selección entra con ambas.
            db.Cards.Add(new Card { Id = c1, NoteId = n1, Question = "P1", Answer = "R1", CreatedAt = Ahora, ApprovedAt = Ahora, Schedule = new ReviewSchedule { Id = Guid.NewGuid(), CardId = c1, Interval = 30, EaseFactor = 2.5, Repetitions = 4, NextReview = Proximo } });
            db.Cards.Add(new Card { Id = c2, NoteId = n2, Question = "P2", Answer = "R2", CreatedAt = Ahora, Schedule = Sm2Scheduler.CreateInitial(c2) });
            return Task.CompletedTask;
        });
        return (c1, c2);
    }
}
