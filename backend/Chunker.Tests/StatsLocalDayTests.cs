using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Spec study-stats (G3): "hoy", la racha y los repasos de hoy se cuentan en el
/// día LOCAL del usuario. Se simula UTC-4 con una zona personalizada para que el
/// test no dependa de la zona de la máquina donde corre.
/// </summary>
public class StatsLocalDayTests : IDisposable
{
    private static readonly TimeZoneInfo UtcMenos4 =
        TimeZoneInfo.CreateCustomTimeZone("UTC-4", TimeSpan.FromHours(-4), "UTC-4", "UTC-4");

    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;

    public StatsLocalDayTests()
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
    public async Task Pomodoro_de_las_20_locales_del_14_no_cuenta_como_hoy_a_las_09_locales_del_15()
    {
        // Escenario de la spec: 20:00 locales del 14 = 00:00 UTC del 15.
        // A las 09:00 locales del 15 (13:00 UTC del 15) ese pomodoro es de AYER local.
        // La versión vieja, con el día UTC, lo contaría como hoy.
        var (materia, tema) = await SembrarMateriaAsync();
        await SembrarPomodoroAsync(tema, materia, new DateTime(2026, 10, 15, 0, 0, 0, DateTimeKind.Utc));

        var stats = await new StatsRepository(_contexto)
            .GetStatsAsync(new DateTime(2026, 10, 15, 13, 0, 0, DateTimeKind.Utc), UtcMenos4);

        Assert.Equal(0, stats.PomodorosToday);
    }

    [Fact]
    public async Task Pomodoro_de_las_09_locales_del_14_cuenta_como_hoy_a_las_22_locales_del_14()
    {
        // 09:00 locales del 14 = 13:00 UTC del 14. Ahora: 22:00 locales del 14 = 02:00 UTC del 15.
        // La versión vieja compara el día UTC del pomodoro (14) con el de ahora (15) y no lo cuenta.
        var (materia, tema) = await SembrarMateriaAsync();
        await SembrarPomodoroAsync(tema, materia, new DateTime(2026, 10, 14, 13, 0, 0, DateTimeKind.Utc));

        var stats = await new StatsRepository(_contexto)
            .GetStatsAsync(new DateTime(2026, 10, 15, 2, 0, 0, DateTimeKind.Utc), UtcMenos4);

        Assert.Equal(1, stats.PomodorosToday);
    }

    [Fact]
    public async Task Repasos_entre_19_y_23_locales_cuentan_como_hoy_durante_todo_ese_dia_local()
    {
        // Cinco repasos entre las 19:00 y las 23:00 locales del 14 (23:00 UTC del 14 a 03:00 UTC del 15).
        var (materia, tema) = await SembrarMateriaAsync();
        var tarjeta = await SembrarTarjetaAsync(tema);
        var repasos = new[]
        {
            new DateTime(2026, 10, 14, 23, 10, 0, DateTimeKind.Utc),
            new DateTime(2026, 10, 14, 23, 40, 0, DateTimeKind.Utc),
            new DateTime(2026, 10, 15, 0, 10, 0, DateTimeKind.Utc),
            new DateTime(2026, 10, 15, 1, 10, 0, DateTimeKind.Utc),
            new DateTime(2026, 10, 15, 2, 10, 0, DateTimeKind.Utc),
        };
        foreach (var fecha in repasos)
            _contexto.ReviewLogs.Add(new ReviewLog { Id = Guid.NewGuid(), CardId = tarjeta.Id, Date = fecha, Grade = "Bien" });
        await _contexto.SaveChangesAsync();

        // A las 23:30 locales del 14 (03:30 UTC del 15), los cinco siguen contando.
        var stats = await new StatsRepository(_contexto)
            .GetStatsAsync(new DateTime(2026, 10, 15, 3, 30, 0, DateTimeKind.Utc), UtcMenos4);

        Assert.Equal(5, stats.ReviewsDoneToday);
    }

    [Fact]
    public async Task Racha_estudiando_cada_dia_a_las_21_locales_cuenta_un_dia_por_dia_local()
    {
        // 21:00 locales del 10 al 14 de octubre = 01:00 UTC del 11 al 15.
        var (materia, tema) = await SembrarMateriaAsync();
        for (var dia = 11; dia <= 15; dia++)
            await SembrarPomodoroAsync(tema, materia, new DateTime(2026, 10, dia, 1, 0, 0, DateTimeKind.Utc));

        // Ahora: 22:00 locales del 14 (02:00 UTC del 15).
        var stats = await new StatsRepository(_contexto)
            .GetStatsAsync(new DateTime(2026, 10, 15, 2, 0, 0, DateTimeKind.Utc), UtcMenos4);

        Assert.Equal(5, stats.StreakDays);
    }

    [Fact]
    public async Task Pomodoro_cancelado_no_cuenta_ni_en_hoy_ni_en_la_racha()
    {
        // G4: un foco cancelado en el servidor no es un ciclo logrado.
        var (materia, tema) = await SembrarMateriaAsync();
        await SembrarPomodoroAsync(tema, materia, new DateTime(2026, 10, 15, 1, 0, 0, DateTimeKind.Utc), PomodoroStatus.Cancelled);

        var stats = await new StatsRepository(_contexto)
            .GetStatsAsync(new DateTime(2026, 10, 15, 1, 30, 0, DateTimeKind.Utc), UtcMenos4);

        Assert.Equal(0, stats.PomodorosToday);
        Assert.Equal(0, stats.StreakDays);
    }

    // ---------- Siembra ----------

    private async Task<(Subject Materia, Topic Tema)> SembrarMateriaAsync()
    {
        var ahora = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
        var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = ahora };
        var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Tema", CreatedAt = ahora };
        _contexto.Subjects.Add(materia);
        _contexto.Topics.Add(tema);
        await _contexto.SaveChangesAsync();
        return (materia, tema);
    }

    private async Task<Card> SembrarTarjetaAsync(Topic tema)
    {
        var ahora = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
        var nota = new Note { Id = Guid.NewGuid(), TopicId = tema.Id, Title = "[TEST] Nota", Body = "x", CreatedAt = ahora };
        var tarjeta = new Card { Id = Guid.NewGuid(), NoteId = nota.Id, Question = "[TEST] q", Answer = "[TEST] a", CreatedAt = ahora, ApprovedAt = ahora };
        _contexto.Notes.Add(nota);
        _contexto.Cards.Add(tarjeta);
        await _contexto.SaveChangesAsync();
        return tarjeta;
    }

    private async Task SembrarPomodoroAsync(
        Topic tema, Subject materia, DateTime completadoUtc, PomodoroStatus estado = PomodoroStatus.Complete)
    {
        _contexto.PomodoroSessions.Add(new PomodoroSession
        {
            Id = Guid.NewGuid(),
            SubjectId = materia.Id,
            TopicId = tema.Id,
            FocusPhaseMin = 25,
            NotesPhaseMin = 5,
            OffScreenPhaseMin = 3,
            StartedAt = completadoUtc.AddMinutes(-25),
            CompletedAt = completadoUtc,
            Status = estado,
        });
        await _contexto.SaveChangesAsync();
    }
}
