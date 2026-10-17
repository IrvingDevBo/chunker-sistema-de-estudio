using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Domain.Entities;

namespace Chunker.Tests;

/// <summary>
/// Pasada independiente (modo B): casos borde de <c>GET /api/reviews/due?topics=</c> y de
/// <c>topicIds</c> en el detalle de ronda. Datos [TEST] sobre SQLite temporal.
/// </summary>
public class CardsReviewTopicsEdgeTests
{
    private const string Ruta = "/api/reviews/due";

    [Fact]
    public async Task Topics_Vacio_Equivale_A_Sin_Filtro()
    {
        using var f = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(f);
        var cola = await PedirAsync(f.CreateClient(), $"{Ruta}?topics=");
        Assert.Equal(new HashSet<Guid> { d.C1, d.C2 }, cola.ToHashSet());
    }

    [Fact]
    public async Task Topics_Con_Mezcla_De_Validos_E_Invalidos_Ignora_Los_Invalidos()
    {
        using var f = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(f);
        var cola = await PedirAsync(f.CreateClient(), $"{Ruta}?topics=basura,{d.T1},123");
        Assert.Equal(new HashSet<Guid> { d.C1 }, cola.ToHashSet());
    }

    [Fact]
    public async Task Topics_Con_Guid_Inexistente_Devuelve_Vacio()
    {
        using var f = new ChunkerWebApplicationFactory();
        await SembrarAsync(f);
        var cola = await PedirAsync(f.CreateClient(), $"{Ruta}?topics={Guid.NewGuid()}");
        Assert.Empty(cola);
    }

    [Fact]
    public async Task Topics_Y_Subjects_Disjuntos_Devuelven_Vacio()
    {
        using var f = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(f);
        // T1 es de S1; se pide la materia S2 => intersección vacía.
        var cola = await PedirAsync(f.CreateClient(), $"{Ruta}?subjects={d.S2}&topics={d.T1}");
        Assert.Empty(cola);
    }

    [Fact]
    public async Task Topics_Con_Espacios_Y_Comas_Repetidas_Se_Tolera()
    {
        using var f = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(f);
        var cola = await PedirAsync(f.CreateClient(), $"{Ruta}?topics=,%20{d.T2}%20,,");
        Assert.Equal(new HashSet<Guid> { d.C2 }, cola.ToHashSet());
    }

    [Fact]
    public async Task Topics_Con_Subjects_Invalido_Sigue_Siendo_Fail_Closed()
    {
        using var f = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(f);
        var cola = await PedirAsync(f.CreateClient(), $"{Ruta}?subjects=basura&topics={d.T1}");
        Assert.Empty(cola);
    }

    [Fact]
    public async Task Get_De_Ronda_Tambien_Expone_TopicIds()
    {
        using var f = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(f);
        var c = f.CreateClient();
        var creada = await c.PostAsJsonAsync("/api/rondas", new { topicIds = new[] { d.T1 }, turbo = true });
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);
        using var j1 = JsonDocument.Parse(await creada.Content.ReadAsStringAsync());
        var id = j1.RootElement.GetProperty("id").GetGuid();

        using var j2 = JsonDocument.Parse(await c.GetStringAsync($"/api/rondas/{id}"));
        var ids = j2.RootElement.GetProperty("topicIds").EnumerateArray().Select(e => e.GetGuid()).ToList();
        Assert.Equal(new List<Guid> { d.T1 }, ids);
    }

    [Fact]
    public async Task Ronda_Con_Tema_Duplicado_Expone_TopicIds_Sin_Repetir()
    {
        using var f = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(f);
        var resp = await f.CreateClient().PostAsJsonAsync("/api/rondas", new { topicIds = new[] { d.T1, d.T1 }, turbo = true });
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        using var j = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        Assert.Single(j.RootElement.GetProperty("topicIds").EnumerateArray());
    }

    private static async Task<List<Guid>> PedirAsync(HttpClient c, string ruta)
    {
        var r = await c.GetAsync(ruta);
        r.EnsureSuccessStatusCode();
        using var j = JsonDocument.Parse(await r.Content.ReadAsStringAsync());
        return j.RootElement.EnumerateArray().Select(e => e.GetProperty("cardId").GetGuid()).ToList();
    }

    private sealed record Datos(Guid S1, Guid S2, Guid T1, Guid T2, Guid C1, Guid C2);

    /// <summary>S1/T1/C1 y S2/T2/C2, ambas tarjetas vencidas.</summary>
    private static async Task<Datos> SembrarAsync(ChunkerWebApplicationFactory f)
    {
        var now = DateTime.UtcNow;
        now = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
        var d = new Datos(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await f.SeedAsync(db =>
        {
            foreach (var (s, t, c) in new[] { (d.S1, d.T1, d.C1), (d.S2, d.T2, d.C2) })
            {
                var nota = new Note { Id = Guid.NewGuid(), TopicId = t, Title = "[TEST] N", Body = "[TEST] b", CreatedAt = now };
                db.Subjects.Add(new Subject { Id = s, Name = "[TEST] " + s, Type = SubjectType.Study, CreatedAt = now });
                db.Topics.Add(new Topic { Id = t, SubjectId = s, Name = "[TEST] T", CreatedAt = now });
                db.Notes.Add(nota);
                db.Cards.Add(new Card { Id = c, NoteId = nota.Id, Question = "[TEST] p", Answer = "[TEST] r", CreatedAt = now, ApprovedAt = now });
                db.ReviewSchedules.Add(new ReviewSchedule { Id = Guid.NewGuid(), CardId = c, Interval = 10, NextReview = now.AddDays(-1) });
            }
            return Task.CompletedTask;
        });
        return d;
    }
}
