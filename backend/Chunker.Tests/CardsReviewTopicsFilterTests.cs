using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;

namespace Chunker.Tests;

/// <summary>
/// Cierre guiado de ronda (GRUPO 7): filtro opcional <c>topics=</c> en <c>GET /api/reviews/due</c>
/// y <c>topicIds</c> en el detalle de ronda. Endpoint real sobre SQLite temporal, datos [TEST].
///
/// Por qué existe: "Calificá en repaso" desde una ronda debe llevar a repasar SOLO los temas de esa
/// ronda (enfocar por tema mientras se comprende), sin cambiar el repaso mezclado de siempre.
/// </summary>
public class CardsReviewTopicsFilterTests
{
    private const string RutaCola = "/api/reviews/due";

    [Fact]
    public async Task Sin_Topics_Devuelve_Todas_Las_Vencidas()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(fabrica);
        var cola = await PedirColaAsync(fabrica.CreateClient(), RutaCola);
        Assert.Equal(new HashSet<Guid> { d.C1, d.C2, d.C3 }, cola.ToHashSet());
    }

    [Fact]
    public async Task Topics_Acota_A_Los_Temas_Pedidos()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(fabrica);
        var cola = await PedirColaAsync(fabrica.CreateClient(), $"{RutaCola}?topics={d.T1},{d.T3}");
        Assert.Equal(new HashSet<Guid> { d.C1, d.C3 }, cola.ToHashSet());
    }

    [Fact]
    public async Task Topics_Y_Subjects_Se_Combinan_Como_Interseccion()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(fabrica);
        // T1 y T2 son de la materia S1; T3 de S2. subjects=S1 + topics=T1,T3 => solo T1.
        var cola = await PedirColaAsync(fabrica.CreateClient(), $"{RutaCola}?subjects={d.S1}&topics={d.T1},{d.T3}");
        Assert.Equal(new HashSet<Guid> { d.C1 }, cola.ToHashSet());
    }

    [Fact]
    public async Task Topics_Sin_Ids_Validos_Es_Fail_Closed()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarAsync(fabrica);
        var cola = await PedirColaAsync(fabrica.CreateClient(), $"{RutaCola}?topics=basura");
        Assert.Empty(cola);
    }

    [Fact]
    public async Task Detalle_De_Ronda_Expone_TopicIds()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var d = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var resp = await cliente.PostAsJsonAsync("/api/rondas", new { topicIds = new[] { d.T1, d.T3 }, turbo = true });
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        using var json = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var ids = json.RootElement.GetProperty("topicIds").EnumerateArray().Select(e => e.GetGuid()).ToHashSet();
        Assert.Equal(new HashSet<Guid> { d.T1, d.T3 }, ids);
    }

    private static async Task<List<Guid>> PedirColaAsync(HttpClient cliente, string ruta)
    {
        var respuesta = await cliente.GetAsync(ruta);
        respuesta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        return json.RootElement.EnumerateArray().Select(e => e.GetProperty("cardId").GetGuid()).ToList();
    }

    private sealed record Datos(Guid S1, Guid S2, Guid T1, Guid T2, Guid T3, Guid C1, Guid C2, Guid C3);

    /// <summary>S1 tiene T1 (C1) y T2 (C2); S2 tiene T3 (C3). Las tres vencidas.</summary>
    private static async Task<Datos> SembrarAsync(ChunkerWebApplicationFactory fabrica)
    {
        var now = DateTime.UtcNow;
        now = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
        var d = new Datos(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        await fabrica.SeedAsync(db =>
        {
            db.Subjects.Add(new Subject { Id = d.S1, Name = "[TEST] S1", Type = SubjectType.Study, CreatedAt = now });
            db.Subjects.Add(new Subject { Id = d.S2, Name = "[TEST] S2", Type = SubjectType.Study, CreatedAt = now });
            Agregar(db, d.S1, d.T1, d.C1, now);
            Agregar(db, d.S1, d.T2, d.C2, now);
            Agregar(db, d.S2, d.T3, d.C3, now);
            return Task.CompletedTask;
        });
        return d;
    }

    private static void Agregar(ChunkerDbContext db, Guid subjectId, Guid topicId, Guid cardId, DateTime now)
    {
        var nota = new Note { Id = Guid.NewGuid(), TopicId = topicId, Title = "[TEST] Nota", Body = "[TEST] cuerpo", CreatedAt = now };
        db.Topics.Add(new Topic { Id = topicId, SubjectId = subjectId, Name = "[TEST] Tema", CreatedAt = now });
        db.Notes.Add(nota);
        db.Cards.Add(new Card { Id = cardId, NoteId = nota.Id, Question = "[TEST] p", Answer = "[TEST] r", CreatedAt = now, ApprovedAt = now });
        db.ReviewSchedules.Add(new ReviewSchedule { Id = Guid.NewGuid(), CardId = cardId, Interval = 10, NextReview = now.AddDays(-1) });
    }
}
