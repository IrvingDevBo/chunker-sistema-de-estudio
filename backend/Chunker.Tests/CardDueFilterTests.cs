using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Chunker.Tests.Fakes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Filtro de materias en la cola y el conteo de repaso (D4, spec scoped-review).
///
/// CONCEPTO: el filtro es un parámetro OPCIONAL (<c>subjectIds</c>). Null o vacío
/// = comportamiento actual (ya blindado por <see cref="CardDueQueueCharacterizationTests"/>).
/// Con ids: <c>WHERE Topic.SubjectId IN (...)</c> y la cola SIGUE barajada entre
/// las materias elegidas. Por qué: elegir un subconjunto no debe convertir el
/// repaso en práctica en bloque (interleaving, LHTL ficha 7).
///
/// Por qué SQLite en memoria: el IN y el COUNT filtrado se traducen a SQL; un fake
/// LINQ no detectaría un error de traducción.
/// </summary>
public class CardDueFilterTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;
    private readonly CardRepository _repositorio;
    private readonly CardService _servicio;

    // Momento de referencia FIJO para los repositorios (ellos reciben "ahora").
    private static readonly DateTime Ahora = new(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc);

    public CardDueFilterTests()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();

        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>()
            .UseSqlite(_conexion)
            .Options;

        _contexto = new ChunkerDbContext(opciones);
        _contexto.Database.EnsureCreated();

        _repositorio = new CardRepository(_contexto);

        // El servicio usa DateTime.UtcNow internamente: sus pruebas siembran con margen
        // de días respecto al reloj real (ver _ahoraReal).
        _servicio = new CardService(
            cards: _repositorio,
            notes: null!,
            study: new FakeStudyRepositoryParaSugerencias(),
            topics: null!,
            subjects: new FakeRepository<Subject>(),
            schedules: null!,
            logs: null!,
            unitOfWork: null!,
            createValidator: null!,
            updateValidator: null!,
            reviewValidator: null!,
            loteValidator: null!);
    }

    private readonly DateTime _ahoraReal = DateTime.UtcNow;

    public void Dispose()
    {
        _contexto.Dispose();
        _conexion.Dispose();
    }

    // ---------- Repositorio: ListDueAsync / CountDueAsync con subjectIds ----------

    [Fact]
    public async Task Cola_Filtrada_Devuelve_Solo_Las_Vencidas_De_Las_Materias_Elegidas()
    {
        var a = await CrearMateriaAsync("[TEST] Materia A");
        var b = await CrearMateriaAsync("[TEST] Materia B");
        var c = await CrearMateriaAsync("[TEST] Materia C");
        await CrearTarjetaAsync(await CrearTemaAsync(a.Id, "[TEST] Tema A"), Ahora.AddDays(-1));
        await CrearTarjetaAsync(await CrearTemaAsync(a.Id, "[TEST] Tema A2"), Ahora.AddDays(-2));
        await CrearTarjetaAsync(await CrearTemaAsync(b.Id, "[TEST] Tema B"), Ahora.AddDays(-1));
        await CrearTarjetaAsync(await CrearTemaAsync(c.Id, "[TEST] Tema C"), Ahora.AddDays(-1));

        var cola = await _repositorio.ListDueAsync(Ahora, new[] { a.Id, b.Id });

        Assert.Equal(3, cola.Count);
        Assert.All(cola, t => Assert.Contains(t.Note!.Topic!.SubjectId, new[] { a.Id, b.Id }));
    }

    [Fact]
    public async Task Conteo_Filtrado_Cuenta_Solo_Las_Vencidas_De_Las_Materias_Elegidas()
    {
        var a = await CrearMateriaAsync("[TEST] Materia A");
        var b = await CrearMateriaAsync("[TEST] Materia B");
        var c = await CrearMateriaAsync("[TEST] Materia C");
        await CrearTarjetaAsync(await CrearTemaAsync(a.Id, "[TEST] Tema A"), Ahora.AddDays(-1));
        await CrearTarjetaAsync(await CrearTemaAsync(a.Id, "[TEST] Tema A2"), Ahora.AddDays(-2));
        await CrearTarjetaAsync(await CrearTemaAsync(b.Id, "[TEST] Tema B"), Ahora.AddDays(-1));
        await CrearTarjetaAsync(await CrearTemaAsync(c.Id, "[TEST] Tema C"), Ahora.AddDays(-1));

        var filtrado = await _repositorio.CountDueAsync(Ahora, new[] { a.Id, b.Id });
        var sinFiltro = await _repositorio.CountDueAsync(Ahora);

        Assert.Equal(3, filtrado);
        Assert.Equal(4, sinFiltro);
    }

    [Fact]
    public async Task Materia_Del_Filtro_Sin_Vencidas_No_Rompe_La_Cola_Ni_El_Conteo()
    {
        var a = await CrearMateriaAsync("[TEST] Materia A");
        var d = await CrearMateriaAsync("[TEST] Materia D sin vencidas");
        await CrearTarjetaAsync(await CrearTemaAsync(a.Id, "[TEST] Tema A"), Ahora.AddDays(-1));
        await CrearTarjetaAsync(await CrearTemaAsync(d.Id, "[TEST] Tema D"), Ahora.AddDays(5)); // futura

        var cola = await _repositorio.ListDueAsync(Ahora, new[] { a.Id, d.Id });
        var cantidad = await _repositorio.CountDueAsync(Ahora, new[] { a.Id, d.Id });

        Assert.Single(cola);
        Assert.Equal(1, cantidad);
    }

    // ---------- Servicio: la cola filtrada sigue barajada ----------

    [Fact]
    public async Task Cola_Filtrada_Por_Varias_Materias_Sigue_Barajada_Y_No_Agrupada()
    {
        // 3 materias x 10 vencidas; el filtro pide solo A y B (20 tarjetas).
        // Agrupada por materia habría 1 cambio (A…A B…B); barajada, muchos más.
        // Probabilidad de caer agrupada por azar ~1e-6: test estable.
        var ids = new List<Guid>();
        foreach (var nombre in new[] { "[TEST] Materia A", "[TEST] Materia B", "[TEST] Materia C" })
        {
            var materia = await CrearMateriaAsync(nombre);
            ids.Add(materia.Id);
            var tema = await CrearTemaAsync(materia.Id, $"{nombre} tema");
            for (var i = 0; i < 10; i++)
                await CrearTarjetaAsync(tema, _ahoraReal.AddDays(-1));
        }

        var cola = await _servicio.GetDueAsync(new[] { ids[0], ids[1] });

        Assert.Equal(20, cola.Count);
        Assert.DoesNotContain(cola, x => x.SubjectName == "[TEST] Materia C");
        var cambiosDeMateria = cola
            .Zip(cola.Skip(1), (anterior, siguiente) => anterior.SubjectName != siguiente.SubjectName)
            .Count(cambio => cambio);
        Assert.True(cambiosDeMateria > 1,
            $"La cola filtrada quedó agrupada por materia ({cambiosDeMateria} cambios).");
    }

    // ---------- Helpers de siembra (datos [TEST]) ----------

    private async Task<Subject> CrearMateriaAsync(string nombre)
    {
        var materia = new Subject { Id = Guid.NewGuid(), Name = nombre, CreatedAt = Ahora };
        _contexto.Subjects.Add(materia);
        await _contexto.SaveChangesAsync();
        return materia;
    }

    private async Task<Topic> CrearTemaAsync(Guid materiaId, string nombre)
    {
        var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materiaId, Name = nombre, CreatedAt = Ahora };
        _contexto.Topics.Add(tema);
        await _contexto.SaveChangesAsync();
        return tema;
    }

    /// <summary>Tarjeta con su agenda. Cadena: Card.NoteId → Note.TopicId → Topic.SubjectId.</summary>
    private async Task CrearTarjetaAsync(Topic tema, DateTime proximoRepaso)
    {
        var nota = new Note
        {
            Id = Guid.NewGuid(),
            TopicId = tema.Id,
            Title = "[TEST] Nota",
            Body = "[TEST] cuerpo",
            CreatedAt = Ahora,
        };
        var tarjeta = new Card
        {
            Id = Guid.NewGuid(),
            NoteId = nota.Id,
            Question = "[TEST] pregunta",
            Answer = "[TEST] respuesta",
            CreatedAt = Ahora,
            // La cola de repaso es RETENCIÓN: solo entran tarjetas APROBADAS. Estas
            // pruebas modelan material de repaso, así que nacen aprobadas (como las
            // deja el backfill del change separar-practica-y-repaso-espaciado).
            ApprovedAt = Ahora,
        };
        _contexto.Notes.Add(nota);
        _contexto.Cards.Add(tarjeta);
        _contexto.ReviewSchedules.Add(new ReviewSchedule
        {
            Id = Guid.NewGuid(),
            CardId = tarjeta.Id,
            NextReview = proximoRepaso,
        });
        await _contexto.SaveChangesAsync();
    }
}
