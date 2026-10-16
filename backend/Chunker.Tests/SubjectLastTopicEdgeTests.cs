using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Pasada independiente (modo B) sobre "último tema por materia": casos borde del agregado
/// (empate de StartedAt, pomodoros ajenos, abandonados). SQLite en memoria; datos [TEST].
/// El sistema es mono-usuario (sin UserId en el dominio): "otra materia" cubre el aislamiento.
/// </summary>
public class SubjectLastTopicEdgeTests : IDisposable
{
    private static readonly DateTime Ahora = new(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc);
    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _db;
    private readonly SubjectRepository _repo;

    public SubjectLastTopicEdgeTests()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();
        _db = new ChunkerDbContext(new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(_conexion).Options);
        _db.Database.EnsureCreated();
        _repo = new SubjectRepository(_db);
    }

    public void Dispose() { _db.Dispose(); _conexion.Dispose(); }

    [Fact]
    public async Task Empate_De_StartedAt_Devuelve_Un_Tema_De_Los_Empatados_Coherente_Con_LastActivity()
    {
        var (m, t1, t2) = await SembrarMateriaConDosTemasAsync("[TEST] Empate");
        var instante = Ahora.AddHours(-3);
        await PomodoroAsync(m, t1, instante, true);
        await PomodoroAsync(m, t2, instante, true);

        var fila = (await _repo.GetAggregatesAsync(Ahora)).Single(x => x.SubjectId == m);

        Assert.Equal(instante, fila.LastActivity);
        // Con empate el desempate no está especificado: solo se exige que no sea nulo y sea uno de los dos,
        // y que id y nombre sean del MISMO tema.
        Assert.Contains(fila.LastTopicId, new Guid?[] { t1, t2 });
        var esperado = fila.LastTopicId == t1 ? "[TEST] T1" : "[TEST] T2";
        Assert.Equal(esperado, fila.LastTopicName);
    }

    [Fact]
    public async Task Pomodoros_De_Otra_Materia_No_Contaminan_El_Ultimo_Tema()
    {
        var (a, ta, _) = await SembrarMateriaConDosTemasAsync("[TEST] A");
        var (b, tb, _) = await SembrarMateriaConDosTemasAsync("[TEST] B");
        await PomodoroAsync(a, ta, Ahora.AddDays(-5), true);
        await PomodoroAsync(b, tb, Ahora.AddMinutes(-1), true); // más reciente, pero de B

        var agregados = await _repo.GetAggregatesAsync(Ahora);

        Assert.Equal(ta, agregados.Single(x => x.SubjectId == a).LastTopicId);
        Assert.Equal(tb, agregados.Single(x => x.SubjectId == b).LastTopicId);
    }

    [Fact]
    public async Task Pomodoro_Abandonado_Mas_Reciente_Define_El_Ultimo_Tema()
    {
        var (m, t1, t2) = await SembrarMateriaConDosTemasAsync("[TEST] Abandonado");
        await PomodoroAsync(m, t1, Ahora.AddDays(-1), true);
        await PomodoroAsync(m, t2, Ahora.AddMinutes(-10), false);

        var fila = (await _repo.GetAggregatesAsync(Ahora)).Single(x => x.SubjectId == m);

        Assert.Equal(t2, fila.LastTopicId);
        Assert.Equal("[TEST] T2", fila.LastTopicName);
    }

    [Fact]
    public async Task Varios_Pomodoros_Del_Mismo_Tema_Devuelven_Ese_Tema()
    {
        var (m, t1, _) = await SembrarMateriaConDosTemasAsync("[TEST] Mismo tema");
        await PomodoroAsync(m, t1, Ahora.AddDays(-2), true);
        await PomodoroAsync(m, t1, Ahora.AddDays(-1), true);

        var fila = (await _repo.GetAggregatesAsync(Ahora)).Single(x => x.SubjectId == m);

        Assert.Equal(t1, fila.LastTopicId);
    }

    private async Task<(Guid m, Guid t1, Guid t2)> SembrarMateriaConDosTemasAsync(string nombre)
    {
        var m = new Subject { Id = Guid.NewGuid(), Name = nombre, CreatedAt = Ahora };
        var t1 = new Topic { Id = Guid.NewGuid(), SubjectId = m.Id, Name = "[TEST] T1", CreatedAt = Ahora };
        var t2 = new Topic { Id = Guid.NewGuid(), SubjectId = m.Id, Name = "[TEST] T2", CreatedAt = Ahora };
        _db.Subjects.Add(m); _db.Topics.Add(t1); _db.Topics.Add(t2);
        await _db.SaveChangesAsync();
        return (m.Id, t1.Id, t2.Id);
    }

    private async Task PomodoroAsync(Guid m, Guid t, DateTime inicio, bool completo)
    {
        _db.PomodoroSessions.Add(new PomodoroSession
        {
            Id = Guid.NewGuid(), SubjectId = m, TopicId = t, StartedAt = inicio,
            CompletedAt = completo ? inicio.AddMinutes(25) : null,
        });
        await _db.SaveChangesAsync();
    }
}
