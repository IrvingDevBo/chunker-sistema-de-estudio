using System.Net;
using System.Text.Json;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Chunker.Tests.Fakes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Pasada independiente de casos borde del change polish-ui-and-ux (modo B).
/// Cubre: conversor UTC de fechas, conteo de pendientes, intervalo previsto,
/// conteos de tarjetas por tema. Todo con datos [TEST] y SQLite en memoria;
/// sin depender de la zona horaria ni de la hora de la máquina.
/// </summary>
public class PolishUiBordesTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly DbContextOptions<ChunkerDbContext> _opciones;
    private static readonly DateTime Ahora = new(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc);

    public PolishUiBordesTests()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();
        _opciones = new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(_conexion).Options;
        using var ctx = new ChunkerDbContext(_opciones);
        ctx.Database.EnsureCreated();
    }

    public void Dispose() => _conexion.Dispose();

    private static async Task<(Subject, Topic)> TemaAsync(ChunkerDbContext ctx, string nombre = "[TEST] Tema")
    {
        var m = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", CreatedAt = Ahora };
        var t = new Topic { Id = Guid.NewGuid(), SubjectId = m.Id, Name = nombre, CreatedAt = Ahora };
        ctx.AddRange(m, t);
        await ctx.SaveChangesAsync();
        return (m, t);
    }

    private static async Task<Card> TarjetaAsync(
        ChunkerDbContext ctx, Topic t, DateTime? approvedAt, ReviewSchedule? agenda)
    {
        var n = new Note { Id = Guid.NewGuid(), TopicId = t.Id, Title = "[TEST] Nota", Body = "x", CreatedAt = Ahora };
        var c = new Card { Id = Guid.NewGuid(), NoteId = n.Id, Question = "[TEST] q", Answer = "[TEST] a", CreatedAt = Ahora, ApprovedAt = approvedAt };
        ctx.AddRange(n, c);
        if (agenda is not null) { agenda.Id = Guid.NewGuid(); agenda.CardId = c.Id; ctx.Add(agenda); }
        await ctx.SaveChangesAsync();
        return c;
    }

    // ---------- Conversor UTC ----------

    [Fact]
    public async Task Conversor_Utc_Nullable_Nulo_Sigue_Nulo_Y_No_Lanza()
    {
        Guid cardId;
        await using (var w = new ChunkerDbContext(_opciones))
        {
            var (_, t) = await TemaAsync(w);
            cardId = (await TarjetaAsync(w, t, approvedAt: null, agenda: null)).Id;
        }
        await using var r = new ChunkerDbContext(_opciones);
        var card = await r.Cards.AsNoTracking().SingleAsync(c => c.Id == cardId);
        Assert.Null(card.ApprovedAt);
        Assert.Equal(DateTimeKind.Utc, card.CreatedAt.Kind);
    }

    [Theory]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public async Task Conversor_Utc_Escritura_Sin_Cambio_Sea_Cual_Sea_El_Kind_De_Entrada(DateTimeKind kind)
    {
        // La escritura no desplaza la hora: se guardan y leen los mismos ticks de reloj;
        // solo la lectura marca el Kind como Utc.
        var entrada = new DateTime(2026, 10, 24, 0, 30, 0, kind);
        Guid cardId;
        await using (var w = new ChunkerDbContext(_opciones))
        {
            var (_, t) = await TemaAsync(w);
            cardId = (await TarjetaAsync(w, t, approvedAt: entrada, agenda: null)).Id;
        }
        await using var r = new ChunkerDbContext(_opciones);
        var leida = (await r.Cards.AsNoTracking().SingleAsync(c => c.Id == cardId)).ApprovedAt!.Value;
        Assert.Equal(DateTimeKind.Utc, leida.Kind);
        Assert.Equal(entrada.Ticks, leida.Ticks);
    }

    [Fact]
    public async Task Conversor_Utc_No_Cambia_El_Texto_Guardado_En_La_Base()
    {
        await using var w = new ChunkerDbContext(_opciones);
        var (_, t) = await TemaAsync(w);
        await TarjetaAsync(w, t, approvedAt: new DateTime(2026, 10, 24, 0, 30, 0, DateTimeKind.Utc), agenda: null);

        using var cmd = _conexion.CreateCommand();
        cmd.CommandText = "SELECT ApprovedAt FROM Cards";
        Assert.Equal("2026-10-24 00:30:00", (string)cmd.ExecuteScalar()!);
    }

    [Fact]
    public async Task Conversor_Utc_Las_Comparaciones_En_Sql_Siguen_Funcionando()
    {
        await using var w = new ChunkerDbContext(_opciones);
        var (_, t) = await TemaAsync(w);
        await TarjetaAsync(w, t, Ahora, new ReviewSchedule { NextReview = Ahora });
        Assert.Equal(1, await w.ReviewSchedules.CountAsync(s => s.NextReview <= Ahora));
    }

    // ---------- Conteo de pendientes ----------

    [Fact]
    public async Task Pendientes_Agenda_Vencida_Exacta_En_Now_Cuenta_Y_Un_Tick_Despues_No()
    {
        await using var ctx = new ChunkerDbContext(_opciones);
        var (_, t) = await TemaAsync(ctx);
        await TarjetaAsync(ctx, t, Ahora, new ReviewSchedule { NextReview = Ahora });
        await TarjetaAsync(ctx, t, Ahora, new ReviewSchedule { NextReview = Ahora.AddTicks(1) });

        var stats = await new StatsRepository(ctx).GetStatsAsync(Ahora);

        Assert.Equal(1, stats.PendingReviews);
        Assert.Equal(1, await new CardRepository(ctx).CountDueAsync(Ahora));
    }

    [Fact]
    public async Task Pendientes_Tarjeta_Sin_Agenda_O_Sin_Aprobar_No_Cuenta_Ni_Rompe()
    {
        await using var ctx = new ChunkerDbContext(_opciones);
        var (_, t) = await TemaAsync(ctx);
        await TarjetaAsync(ctx, t, Ahora, agenda: null);                                          // sin agenda
        await TarjetaAsync(ctx, t, null, new ReviewSchedule { NextReview = Ahora.AddDays(-9) });   // en práctica
        await TarjetaAsync(ctx, t, Ahora, new ReviewSchedule { NextReview = Ahora.AddDays(-1) });  // la única válida

        var stats = await new StatsRepository(ctx).GetStatsAsync(Ahora);

        Assert.Equal(1, stats.PendingReviews);
    }

    [Fact]
    public async Task Pendientes_Sin_Ninguna_Tarjeta_Es_Cero()
    {
        await using var ctx = new ChunkerDbContext(_opciones);
        var stats = await new StatsRepository(ctx).GetStatsAsync(Ahora);
        Assert.Equal(0, stats.PendingReviews);
    }

    // ---------- Intervalo previsto ----------

    private static CardService Servicio(ChunkerDbContext ctx) => new(
        cards: new CardRepository(ctx), notes: null!,
        study: new FakeStudyRepositoryParaSugerencias(), topics: null!, subjects: new FakeRepository<Subject>(), schedules: null!,
        logs: null!, unitOfWork: null!, createValidator: null!, updateValidator: null!,
        reviewValidator: null!, loteValidator: null!);

    [Fact]
    public async Task Preview_Repeticiones_0_Da_Valores_Concretos_De_Again_Hard_Good_Easy()
    {
        await using var ctx = new ChunkerDbContext(_opciones);
        var (_, t) = await TemaAsync(ctx);
        await TarjetaAsync(ctx, t, Ahora, new ReviewSchedule { NextReview = DateTime.UtcNow.AddDays(-1), Repetitions = 0, Interval = 0 });

        var p = Assert.Single(await Servicio(ctx).GetDueAsync()).IntervalPreview!;

        Assert.Equal(0, p.Again);   // Otra vez vuelve hoy
        Assert.Equal(1, p.Hard);
        Assert.Equal(1, p.Good);
        Assert.Equal(2, p.Easy);
    }

    [Fact]
    public async Task Preview_Repeticiones_2_Es_Nueva_Y_Good_Salta_Al_Intervalo_Multiplicado()
    {
        await using var ctx = new ChunkerDbContext(_opciones);
        var (_, t) = await TemaAsync(ctx);
        await TarjetaAsync(ctx, t, Ahora, new ReviewSchedule { NextReview = DateTime.UtcNow.AddDays(-1), Repetitions = 2, Interval = 6, EaseFactor = 2.5 });

        var dto = Assert.Single(await Servicio(ctx).GetDueAsync());

        Assert.True(dto.IsNew);
        Assert.Equal(15, dto.IntervalPreview!.Good); // 3.ª repetición: round(6 * 2.5)
        Assert.Equal(0, dto.IntervalPreview.Again);
    }

    [Fact]
    public async Task Preview_Armar_La_Cola_Dos_Veces_No_Muta_Ni_Persiste_La_Agenda_Y_Es_Estable()
    {
        await using var ctx = new ChunkerDbContext(_opciones);
        var (_, t) = await TemaAsync(ctx);
        var vence = DateTime.UtcNow.AddDays(-1);
        await TarjetaAsync(ctx, t, Ahora, new ReviewSchedule { NextReview = vence, Repetitions = 1, Interval = 1, EaseFactor = 2.1 });
        var svc = Servicio(ctx);

        var a = Assert.Single(await svc.GetDueAsync()).IntervalPreview!;
        var b = Assert.Single(await svc.GetDueAsync()).IntervalPreview!;

        Assert.Equal(a, b);
        await using var r = new ChunkerDbContext(_opciones);
        var s = await r.ReviewSchedules.AsNoTracking().SingleAsync();
        Assert.Equal(1, s.Repetitions);
        Assert.Equal(1, s.Interval);
        Assert.Equal(2.1, s.EaseFactor, 3);
        Assert.Equal(vence.Ticks, s.NextReview.Ticks);
        Assert.Null(s.LastResult);
        Assert.Empty(r.ReviewLogs);
    }

    [Fact]
    public async Task Cola_Ignora_Tarjeta_Sin_Agenda_Sin_Lanzar()
    {
        await using var ctx = new ChunkerDbContext(_opciones);
        var (_, t) = await TemaAsync(ctx);
        await TarjetaAsync(ctx, t, Ahora, agenda: null);
        Assert.Empty(await Servicio(ctx).GetDueAsync());
    }

    // ---------- Tarjetas por tema ----------

    [Fact]
    public async Task HardStart_Tema_Sin_Notas_Y_Tema_Con_Notas_Sin_Tarjetas_Reportan_Cero()
    {
        await using var ctx = new ChunkerDbContext(_opciones);
        var (m, vacio) = await TemaAsync(ctx, "[TEST] Vacío");
        var conNota = new Topic { Id = Guid.NewGuid(), SubjectId = m.Id, Name = "[TEST] Solo nota", CreatedAt = Ahora };
        ctx.Add(conNota);
        ctx.Add(new Note { Id = Guid.NewGuid(), TopicId = conNota.Id, Title = "[TEST] n", Body = "x", CreatedAt = Ahora });
        await ctx.SaveChangesAsync();

        var temas = await new StudyRepository(ctx).GetTopicsByDifficultyAsync();

        var v = temas.Single(x => x.TopicId == vacio.Id);
        Assert.Equal((0, 0, 0), (v.Notes, v.Cards, v.CardsInPractice));
        var s = temas.Single(x => x.TopicId == conNota.Id);
        Assert.Equal((1, 0, 0), (s.Notes, s.Cards, s.CardsInPractice));
    }

    [Fact]
    public async Task HardStart_Todas_Aprobadas_Da_EnPractica_Cero_Y_Tarjetas_De_Varias_Notas_Se_Suman()
    {
        await using var ctx = new ChunkerDbContext(_opciones);
        var (_, t) = await TemaAsync(ctx);
        await TarjetaAsync(ctx, t, Ahora, null);
        await TarjetaAsync(ctx, t, Ahora, null);

        var dto = (await new StudyRepository(ctx).GetTopicsByDifficultyAsync()).Single(x => x.TopicId == t.Id);

        Assert.Equal(2, dto.Notes);
        Assert.Equal(2, dto.Cards);
        Assert.Equal(0, dto.CardsInPractice);
    }
}

/// <summary>Endpoint GET /api/subjects/{id}/notes: bordes de contenido y orden.</summary>
public class SubjectNotesBordesTests
{
    private static async Task<List<JsonElement>> PedirAsync(ChunkerWebApplicationFactory f, Guid id)
    {
        var r = await f.CreateClient().GetAsync($"/api/subjects/{id}/notes");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return JsonDocument.Parse(await r.Content.ReadAsStringAsync()).RootElement.EnumerateArray().ToList();
    }

    [Fact]
    public async Task Materia_Sin_Temas_Devuelve_Lista_Vacia_200()
    {
        using var f = new ChunkerWebApplicationFactory();
        var id = Guid.NewGuid();
        await f.SeedAsync(db => { db.Subjects.Add(new Subject { Id = id, Name = "[TEST] Sin temas", CreatedAt = DateTime.UtcNow }); return Task.CompletedTask; });
        Assert.Empty(await PedirAsync(f, id));
    }

    [Fact]
    public async Task Materia_Con_Temas_Sin_Notas_Devuelve_Lista_Vacia()
    {
        using var f = new ChunkerWebApplicationFactory();
        var id = Guid.NewGuid();
        await f.SeedAsync(db =>
        {
            db.Subjects.Add(new Subject { Id = id, Name = "[TEST] Materia", CreatedAt = DateTime.UtcNow });
            db.Topics.Add(new Topic { Id = Guid.NewGuid(), SubjectId = id, Name = "[TEST] Tema vacío", CreatedAt = DateTime.UtcNow });
            return Task.CompletedTask;
        });
        Assert.Empty(await PedirAsync(f, id));
    }

    [Fact]
    public async Task Orden_Es_Estable_Por_Tema_Y_Dentro_De_Cada_Tema_La_Mas_Reciente_Primero()
    {
        using var f = new ChunkerWebApplicationFactory();
        var id = Guid.NewGuid();
        var t0 = new DateTime(2026, 10, 1, 10, 0, 0, DateTimeKind.Utc);
        await f.SeedAsync(db =>
        {
            db.Subjects.Add(new Subject { Id = id, Name = "[TEST] Materia", CreatedAt = t0 });
            var tb = new Topic { Id = Guid.NewGuid(), SubjectId = id, Name = "[TEST] B", CreatedAt = t0 };
            var ta = new Topic { Id = Guid.NewGuid(), SubjectId = id, Name = "[TEST] A", CreatedAt = t0 };
            db.Topics.AddRange(tb, ta);
            db.Notes.AddRange(
                new Note { Id = Guid.NewGuid(), TopicId = tb.Id, Title = "B-vieja", Body = "x", CreatedAt = t0 },
                new Note { Id = Guid.NewGuid(), TopicId = ta.Id, Title = "A-vieja", Body = "x", CreatedAt = t0 },
                new Note { Id = Guid.NewGuid(), TopicId = ta.Id, Title = "A-nueva", Body = "x", CreatedAt = t0.AddHours(1) },
                new Note { Id = Guid.NewGuid(), TopicId = tb.Id, Title = "B-nueva", Body = "x", CreatedAt = t0.AddHours(2) });
            return Task.CompletedTask;
        });

        var titulos = (await PedirAsync(f, id)).Select(n => n.GetProperty("title").GetString()).ToList();
        var otra = (await PedirAsync(f, id)).Select(n => n.GetProperty("title").GetString()).ToList();

        Assert.Equal(new[] { "A-nueva", "A-vieja", "B-nueva", "B-vieja" }, titulos);
        Assert.Equal(titulos, otra);
    }

    [Fact]
    public async Task Las_Fechas_De_Las_Notas_Salen_Con_Z()
    {
        using var f = new ChunkerWebApplicationFactory();
        var id = Guid.NewGuid();
        await f.SeedAsync(db =>
        {
            db.Subjects.Add(new Subject { Id = id, Name = "[TEST] Materia", CreatedAt = DateTime.UtcNow });
            var t = new Topic { Id = Guid.NewGuid(), SubjectId = id, Name = "[TEST] T", CreatedAt = DateTime.UtcNow };
            db.Topics.Add(t);
            db.Notes.Add(new Note { Id = Guid.NewGuid(), TopicId = t.Id, Title = "n", Body = "x", CreatedAt = new DateTime(2026, 10, 24, 0, 30, 0, DateTimeKind.Utc) });
            return Task.CompletedTask;
        });
        var n = Assert.Single(await PedirAsync(f, id));
        Assert.EndsWith("Z", n.GetProperty("createdAt").GetString());
    }
}
