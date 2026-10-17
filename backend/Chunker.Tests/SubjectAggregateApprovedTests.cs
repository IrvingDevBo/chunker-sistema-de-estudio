using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Spec subject-study-overview (change separar-practica-y-repaso-espaciado): los
/// agregados por materia consideran SOLO tarjetas aprobadas. Los repasos pendientes
/// cuentan solo aprobadas vencidas, y el próximo repaso ignora las que están en
/// práctica (todavía no están en la fase de retención).
/// </summary>
public class SubjectAggregateApprovedTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;
    private readonly SubjectRepository _repo;
    private static readonly DateTime Ahora = new(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc);

    public SubjectAggregateApprovedTests()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();
        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(_conexion).Options;
        _contexto = new ChunkerDbContext(opciones);
        _contexto.Database.EnsureCreated();
        _repo = new SubjectRepository(_contexto);
    }

    public void Dispose()
    {
        _contexto.Dispose();
        _conexion.Dispose();
    }

    [Fact]
    public async Task ReviewsDue_Cuenta_Solo_Aprobadas_Vencidas()
    {
        var materia = await CrearMateriaAsync();
        var tema = await CrearTemaAsync(materia.Id);
        // 3 aprobadas y vencidas, 2 aprobadas futuras, 4 en práctica vencidas.
        for (var i = 0; i < 3; i++) await CrearTarjetaAsync(tema, Ahora.AddDays(-1), approved: true);
        for (var i = 0; i < 2; i++) await CrearTarjetaAsync(tema, Ahora.AddDays(5), approved: true);
        for (var i = 0; i < 4; i++) await CrearTarjetaAsync(tema, Ahora.AddDays(-1), approved: false);

        var agregados = await _repo.GetAggregatesAsync(Ahora);
        var ag = agregados.Single(a => a.SubjectId == materia.Id);

        Assert.Equal(3, ag.ReviewsDue);
    }

    [Fact]
    public async Task ProximoRepaso_Ignora_Las_En_Practica()
    {
        var materia = await CrearMateriaAsync();
        var tema = await CrearTemaAsync(materia.Id);
        await CrearTarjetaAsync(tema, Ahora.AddDays(1), approved: false);  // en práctica, vence mañana
        await CrearTarjetaAsync(tema, Ahora.AddDays(10), approved: true);  // aprobada, vence en 10 días

        var agregados = await _repo.GetAggregatesAsync(Ahora);
        var ag = agregados.Single(a => a.SubjectId == materia.Id);

        Assert.Equal(Ahora.AddDays(10), ag.NextReview);
    }

    // ---------- Siembra ----------

    private async Task<Subject> CrearMateriaAsync()
    {
        var m = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Ahora };
        _contexto.Subjects.Add(m);
        await _contexto.SaveChangesAsync();
        return m;
    }

    private async Task<Topic> CrearTemaAsync(Guid materiaId)
    {
        var t = new Topic { Id = Guid.NewGuid(), SubjectId = materiaId, Name = "[TEST] Tema", CreatedAt = Ahora };
        _contexto.Topics.Add(t);
        await _contexto.SaveChangesAsync();
        return t;
    }

    private async Task CrearTarjetaAsync(Topic tema, DateTime proximoRepaso, bool approved)
    {
        var nota = new Note { Id = Guid.NewGuid(), TopicId = tema.Id, Title = "[TEST] Nota", Body = "x", CreatedAt = Ahora };
        var card = new Card { Id = Guid.NewGuid(), NoteId = nota.Id, Question = "[TEST] q", Answer = "[TEST] a", CreatedAt = Ahora, ApprovedAt = approved ? Ahora.AddDays(-30) : null };
        _contexto.Notes.Add(nota);
        _contexto.Cards.Add(card);
        _contexto.ReviewSchedules.Add(new ReviewSchedule { Id = Guid.NewGuid(), CardId = card.Id, NextReview = proximoRepaso });
        await _contexto.SaveChangesAsync();
    }
}
