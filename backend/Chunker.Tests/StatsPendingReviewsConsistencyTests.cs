using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Spec scoped-review (change polish-ui-and-ux): el contador global de repasos
/// pendientes del tablero (stats) usa el MISMO predicado que la cola sin filtro
/// (`due-count`) y que la suma de `reviewsDue` por materia: solo tarjetas
/// APROBADAS y vencidas.
///
/// POR QUÉ comparar las tres fuentes: el bug era que stats contaba también las
/// tarjetas en práctica (5 en vez de 4). Un número que no coincide con la cola
/// rompe la confianza en el tablero; este test fija la igualdad (design D3).
/// </summary>
public class StatsPendingReviewsConsistencyTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;
    private static readonly DateTime Ahora = new(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc);

    public StatsPendingReviewsConsistencyTests()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();
        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(_conexion).Options;
        _contexto = new ChunkerDbContext(opciones);
        _contexto.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _contexto.Dispose();
        _conexion.Dispose();
    }

    [Fact]
    public async Task Stats_Cuenta_Solo_Aprobadas_Vencidas_Igual_Que_La_Cola_Y_Las_Materias()
    {
        // 4 aprobadas vencidas repartidas en dos materias + 1 en práctica vencida.
        var a = await CrearTemaAsync("[TEST] Materia A");
        var b = await CrearTemaAsync("[TEST] Materia B");
        for (var i = 0; i < 3; i++) await CrearTarjetaAsync(a, Ahora.AddDays(-1), approvedAt: Ahora.AddDays(-30));
        await CrearTarjetaAsync(b, Ahora.AddDays(-2), approvedAt: Ahora.AddDays(-30));
        await CrearTarjetaAsync(b, Ahora.AddDays(-1), approvedAt: null); // en práctica: no cuenta

        var stats = await new StatsRepository(_contexto).GetStatsAsync(Ahora);
        var dueCount = await new CardRepository(_contexto).CountDueAsync(Ahora);
        var sumaMaterias = (await new SubjectRepository(_contexto).GetAggregatesAsync(Ahora))
            .Sum(ag => ag.ReviewsDue);

        Assert.Equal(4, stats.PendingReviews);
        Assert.Equal(dueCount, stats.PendingReviews);
        Assert.Equal(sumaMaterias, stats.PendingReviews);
    }

    // ---------- Siembra ----------

    private async Task<Topic> CrearTemaAsync(string nombreMateria)
    {
        var m = new Subject { Id = Guid.NewGuid(), Name = nombreMateria, Type = SubjectType.Study, CreatedAt = Ahora };
        var t = new Topic { Id = Guid.NewGuid(), SubjectId = m.Id, Name = "[TEST] Tema", CreatedAt = Ahora };
        _contexto.Subjects.Add(m);
        _contexto.Topics.Add(t);
        await _contexto.SaveChangesAsync();
        return t;
    }

    private async Task CrearTarjetaAsync(Topic tema, DateTime proximoRepaso, DateTime? approvedAt)
    {
        var nota = new Note { Id = Guid.NewGuid(), TopicId = tema.Id, Title = "[TEST] Nota", Body = "x", CreatedAt = Ahora };
        var card = new Card { Id = Guid.NewGuid(), NoteId = nota.Id, Question = "[TEST] q", Answer = "[TEST] a", CreatedAt = Ahora, ApprovedAt = approvedAt };
        _contexto.Notes.Add(nota);
        _contexto.Cards.Add(card);
        _contexto.ReviewSchedules.Add(new ReviewSchedule { Id = Guid.NewGuid(), CardId = card.Id, NextReview = proximoRepaso });
        await _contexto.SaveChangesAsync();
    }
}
