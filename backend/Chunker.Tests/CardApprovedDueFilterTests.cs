using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Spec scoped-review (change separar-practica-y-repaso-espaciado): la cola de
/// repaso y su conteo incluyen SOLO tarjetas aprobadas. Una tarjeta en práctica
/// (ApprovedAt nulo), aunque esté vencida, NO entra a la retención.
///
/// SQLite real: el filtro se traduce a SQL dentro del repositorio (D3), que es
/// donde SuggestionService y CalendarSynchronizer lo heredan sin tocarse.
/// </summary>
public class CardApprovedDueFilterTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;
    private readonly CardRepository _repo;
    private static readonly DateTime Ahora = new(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc);

    public CardApprovedDueFilterTests()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();
        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(_conexion).Options;
        _contexto = new ChunkerDbContext(opciones);
        _contexto.Database.EnsureCreated();
        _repo = new CardRepository(_contexto);
    }

    public void Dispose()
    {
        _contexto.Dispose();
        _conexion.Dispose();
    }

    [Fact]
    public async Task ListDue_Sin_Filtro_Excluye_Las_En_Practica_Y_El_Conteo_Coincide()
    {
        var materia = await CrearMateriaAsync("[TEST] Materia");
        var tema = await CrearTemaAsync(materia.Id, "[TEST] Tema");
        await CrearTarjetaAsync(tema, Ahora.AddDays(-1), approvedAt: Ahora.AddDays(-30)); // aprobada y vencida
        await CrearTarjetaAsync(tema, Ahora.AddDays(-1), approvedAt: null);               // en práctica y vencida

        var cola = await _repo.ListDueAsync(Ahora);
        var conteo = await _repo.CountDueAsync(Ahora);

        Assert.Single(cola);
        Assert.Equal(1, conteo);
        Assert.All(cola, c => Assert.NotNull(c.ApprovedAt));
    }

    [Fact]
    public async Task ListDue_Con_Filtro_Por_Materia_Excluye_Las_En_Practica()
    {
        var a = await CrearMateriaAsync("[TEST] Materia A");
        var temaA = await CrearTemaAsync(a.Id, "[TEST] Tema A");
        await CrearTarjetaAsync(temaA, Ahora.AddDays(-1), approvedAt: Ahora.AddDays(-30));
        await CrearTarjetaAsync(temaA, Ahora.AddDays(-1), approvedAt: null);

        var cola = await _repo.ListDueAsync(Ahora, new[] { a.Id });
        var conteo = await _repo.CountDueAsync(Ahora, new[] { a.Id });

        Assert.Single(cola);
        Assert.Equal(1, conteo);
    }

    [Fact]
    public async Task Materia_Con_Todas_En_Practica_Devuelve_Vacio_Sin_Error()
    {
        var b = await CrearMateriaAsync("[TEST] Materia B");
        var temaB = await CrearTemaAsync(b.Id, "[TEST] Tema B");
        await CrearTarjetaAsync(temaB, Ahora.AddDays(-1), approvedAt: null);
        await CrearTarjetaAsync(temaB, Ahora.AddDays(-2), approvedAt: null);

        var cola = await _repo.ListDueAsync(Ahora, new[] { b.Id });
        var conteo = await _repo.CountDueAsync(Ahora, new[] { b.Id });

        Assert.Empty(cola);
        Assert.Equal(0, conteo);
    }

    // ---------- Siembra ----------

    private async Task<Subject> CrearMateriaAsync(string nombre)
    {
        var m = new Subject { Id = Guid.NewGuid(), Name = nombre, CreatedAt = Ahora };
        _contexto.Subjects.Add(m);
        await _contexto.SaveChangesAsync();
        return m;
    }

    private async Task<Topic> CrearTemaAsync(Guid materiaId, string nombre)
    {
        var t = new Topic { Id = Guid.NewGuid(), SubjectId = materiaId, Name = nombre, CreatedAt = Ahora };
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
