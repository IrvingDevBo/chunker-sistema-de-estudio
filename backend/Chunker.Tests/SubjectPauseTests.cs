using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Application.DTOs.Cards;
using Chunker.Application.DTOs.Subjects;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tareas 11.2/11.4/11.5 (spec subject-pause): pausar no cambia fechas de repaso; retomar con muchas
/// vencidas entra en regreso con plan; la cola global excluye las pausadas y aplica la cuota del regreso,
/// pero un pedido con <c>?subjects=</c> explícito entrega las de la pausada; el DTO expone el estado; y el
/// puente no cambia con la pausa.
/// </summary>
public class SubjectPauseTests
{
    private static readonly DateTime Base = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    // ---------- 11.2 / 11.5 ----------

    [Fact]
    public async Task Pausar_No_Cambia_Ninguna_Fecha_De_Repaso()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (materia, cardId, proximo) = await SembrarConUnaVencidaAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var resp = await cliente.PostAsJsonAsync($"/api/subjects/{materia}/pause",
            new PauseSubjectDto("priorizo SQL", Base.AddMonths(1)));
        resp.EnsureSuccessStatusCode();
        var dto = (await resp.Content.ReadFromJsonAsync<SubjectDto>())!;

        Assert.NotNull(dto.PausedAt);
        Assert.Equal("priorizo SQL", dto.PauseReason);
        Assert.NotNull(dto.PauseUntil);

        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        var agenda = await db.ReviewSchedules.AsNoTracking().FirstAsync(s => s.CardId == cardId);
        Assert.Equal(proximo, agenda.NextReview); // intacta
    }

    [Fact]
    public async Task Pausar_Sin_Motivo_Ni_Fecha_Igual_Pausa()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (materia, _, _) = await SembrarConUnaVencidaAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var dto = (await (await cliente.PostAsJsonAsync($"/api/subjects/{materia}/pause", new PauseSubjectDto()))
            .Content.ReadFromJsonAsync<SubjectDto>())!;

        Assert.NotNull(dto.PausedAt);
        Assert.Null(dto.PauseReason);
        Assert.Null(dto.PauseUntil);
    }

    [Fact]
    public async Task Retomar_Con_55_Vencidas_Entra_En_Regreso_De_3_Dias()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materia = await SembrarConVencidasAsync(fabrica, 55, pausada: true);
        var cliente = fabrica.CreateClient();

        var dto = (await (await cliente.PostAsync($"/api/subjects/{materia}/resume", null))
            .Content.ReadFromJsonAsync<SubjectDto>())!;

        Assert.Null(dto.PausedAt);
        Assert.NotNull(dto.ReturnPlan);
        Assert.Equal(3, dto.ReturnPlan!.Days);
        Assert.Equal(20, dto.ReturnPlan.PerDay);
    }

    [Fact]
    public async Task Retomar_Con_Pocas_Vencidas_Queda_Activa_Sin_Plan()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materia = await SembrarConVencidasAsync(fabrica, 8, pausada: true);
        var cliente = fabrica.CreateClient();

        var dto = (await (await cliente.PostAsync($"/api/subjects/{materia}/resume", null))
            .Content.ReadFromJsonAsync<SubjectDto>())!;

        Assert.Null(dto.PausedAt);
        Assert.Null(dto.ReturnPlan);
    }

    // ---------- 11.4 cola ----------

    [Fact]
    public async Task La_Cola_Global_Y_El_Contador_Excluyen_La_Materia_En_Pausa()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarConVencidasAsync(fabrica, 30, pausada: true);
        var cliente = fabrica.CreateClient();

        var cola = await cliente.GetFromJsonAsync<List<DueCardDto>>("/api/reviews/due");
        var count = await cliente.GetFromJsonAsync<int>("/api/reviews/due-count");

        Assert.Empty(cola!);
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task Pedir_La_Materia_En_Pausa_Explicita_Si_Entrega_Sus_Tarjetas()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materia = await SembrarConVencidasAsync(fabrica, 5, pausada: true);
        var cliente = fabrica.CreateClient();

        var cola = await cliente.GetFromJsonAsync<List<DueCardDto>>($"/api/reviews/due?subjects={materia}");

        Assert.Equal(5, cola!.Count); // la pausa no bloquea un pedido explícito
    }

    [Fact]
    public async Task En_Regreso_La_Cola_Global_Aplica_La_Cuota_De_20_Y_Continuar_Da_Las_Siguientes()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materia = await SembrarConVencidasAsync(fabrica, 55, pausada: false, enRegreso: true);
        var cliente = fabrica.CreateClient();

        var hoy = await cliente.GetFromJsonAsync<List<DueCardDto>>("/api/reviews/due");
        Assert.Equal(20, hoy!.Count);

        var manana = await cliente.GetFromJsonAsync<List<DueCardDto>>("/api/reviews/due?continueReturn=true");
        Assert.Equal(20, manana!.Count);
        Assert.Empty(hoy.Select(c => c.CardId).Intersect(manana.Select(c => c.CardId)));
    }

    [Fact]
    public async Task El_Puente_No_Cambia_Con_La_Pausa()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materia = await SembrarConVencidasAsync(fabrica, 5, pausada: false);
        var cliente = fabrica.CreateClient();

        var antes = await ContarSugerenciasAsync(cliente);
        await cliente.PostAsJsonAsync($"/api/subjects/{materia}/pause", new PauseSubjectDto());
        var despues = await ContarSugerenciasAsync(cliente);

        Assert.Equal(antes, despues); // el puente no mira la pausa
    }

    private static async Task<int> ContarSugerenciasAsync(HttpClient cliente)
    {
        var json = await cliente.GetFromJsonAsync<JsonElement>("/api/puente");
        return json.GetProperty("sugerencias").GetProperty("items").GetArrayLength();
    }

    // ---------- siembra ----------

    private static async Task<(Guid Materia, Guid Card, DateTime Proximo)> SembrarConUnaVencidaAsync(ChunkerWebApplicationFactory fabrica)
    {
        var materia = Guid.NewGuid();
        var cardId = Guid.NewGuid();
        var proximo = Base.AddDays(-5);
        await fabrica.SeedAsync(db =>
        {
            var tema = Guid.NewGuid();
            var nota = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Base });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = Base });
            db.Notes.Add(new Note { Id = nota, TopicId = tema, Title = "[TEST] Nota", Body = "x", CreatedAt = Base });
            db.Cards.Add(new Card { Id = cardId, NoteId = nota, Question = "P", Answer = "R", CreatedAt = Base, ApprovedAt = Base, Schedule = new ReviewSchedule { Id = Guid.NewGuid(), CardId = cardId, Interval = 10, EaseFactor = 2.5, Repetitions = 2, NextReview = proximo } });
            return Task.CompletedTask;
        });
        return (materia, cardId, proximo);
    }

    private static async Task<Guid> SembrarConVencidasAsync(
        ChunkerWebApplicationFactory fabrica, int cuantas, bool pausada, bool enRegreso = false)
    {
        var materia = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var tema = Guid.NewGuid();
            var nota = Guid.NewGuid();
            db.Subjects.Add(new Subject
            {
                Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Base,
                PausedAt = pausada ? Base.AddDays(-1) : null,
                ResumedAt = enRegreso ? Base : null,
            });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = Base });
            db.Notes.Add(new Note { Id = nota, TopicId = tema, Title = "[TEST] Nota", Body = "x", CreatedAt = Base });
            for (var i = 0; i < cuantas; i++)
            {
                var cardId = Guid.NewGuid();
                db.Cards.Add(new Card { Id = cardId, NoteId = nota, Question = $"P{i}", Answer = "R", CreatedAt = Base, ApprovedAt = Base, Schedule = new ReviewSchedule { Id = Guid.NewGuid(), CardId = cardId, Interval = 10, EaseFactor = 2.5, Repetitions = 2, NextReview = Base.AddDays(-5 - i) } });
            }
            return Task.CompletedTask;
        });
        return materia;
    }
}
