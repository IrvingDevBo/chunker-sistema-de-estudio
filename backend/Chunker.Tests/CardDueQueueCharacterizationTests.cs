using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Chunker.Tests.Fakes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// CARACTERIZACIÓN (nace VERDE) de la cola de repaso SIN filtro de materias.
///
/// CONCEPTO: test de caracterización. Fija el comportamiento ACTUAL antes de
/// tocarlo: la cola global devuelve todas las tarjetas vencidas y las baraja
/// entre materias. Por qué: el filtro nuevo (D4) NO debe cambiar el default. Si
/// alguien rompe el camino sin parámetro, este test lo avisa antes de que llegue
/// a la UI.
///
/// Por qué SQLite en memoria y no fakes: el filtro y el conteo se traducen a SQL
/// (joins Card→Note→Topic→Subject). Un fake LINQ no detectaría un error de
/// traducción; SQLite real sí. El reloj es el real (<c>DateTime.UtcNow</c>) porque
/// <see cref="CardService"/> lo usa internamente; por eso las fechas se siembran
/// con días de margen (vencidas hace 1 día, futuras en 5), sin depender de segundos.
/// </summary>
public class CardDueQueueCharacterizationTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;
    private readonly CardService _servicio;
    private readonly DateTime _ahora = DateTime.UtcNow;

    public CardDueQueueCharacterizationTests()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();

        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>()
            .UseSqlite(_conexion)
            .Options;

        _contexto = new ChunkerDbContext(opciones);
        _contexto.Database.EnsureCreated();

        // Solo se usan el repositorio de tarjetas (real), el de consultas de estudio
        // (fake: devuelve señal de ilusión vacía) y nada más. Los demás argumentos
        // del constructor son de escritura/validación y la cola no los toca.
        _servicio = new CardService(
            cards: new CardRepository(_contexto),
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

    public void Dispose()
    {
        _contexto.Dispose();
        _conexion.Dispose();
    }

    [Fact]
    public async Task Cola_Sin_Filtro_Devuelve_Todas_Las_Vencidas_De_Todas_Las_Materias()
    {
        var a = await CrearMateriaAsync("[TEST] Materia A");
        var b = await CrearMateriaAsync("[TEST] Materia B");
        var c = await CrearMateriaAsync("[TEST] Materia C");
        await CrearTarjetaAsync(await CrearTemaAsync(a.Id, "[TEST] Tema A"), _ahora.AddDays(-1));
        await CrearTarjetaAsync(await CrearTemaAsync(a.Id, "[TEST] Tema A2"), _ahora.AddDays(-1));
        await CrearTarjetaAsync(await CrearTemaAsync(a.Id, "[TEST] Tema A3"), _ahora.AddDays(5)); // futura: no entra
        await CrearTarjetaAsync(await CrearTemaAsync(b.Id, "[TEST] Tema B"), _ahora.AddDays(-1));
        await CrearTarjetaAsync(await CrearTemaAsync(c.Id, "[TEST] Tema C"), _ahora.AddDays(-1));

        var cola = await _servicio.GetDueAsync();
        var cantidad = await _servicio.CountDueAsync();

        Assert.Equal(4, cola.Count);
        Assert.Equal(4, cantidad);
        Assert.Equal(2, cola.Count(x => x.SubjectName == "[TEST] Materia A"));
        Assert.Single(cola, x => x.SubjectName == "[TEST] Materia B");
        Assert.Single(cola, x => x.SubjectName == "[TEST] Materia C");
    }

    [Fact]
    public async Task Cola_Sin_Filtro_Mezcla_Las_Materias_Y_No_Las_Agrupa_En_Bloques()
    {
        // 3 materias x 10 vencidas = 30 tarjetas. Si el barajado funciona, la
        // secuencia de materias cambia de materia muchas veces. Agrupada en bloques
        // por materia solo habría 2 cambios (A…A B…B C…C). Con 30 tarjetas barajadas
        // la probabilidad de caer en esos 2 cambios es ~1e-12: el test es estable.
        foreach (var nombre in new[] { "[TEST] Materia X", "[TEST] Materia Y", "[TEST] Materia Z" })
        {
            var materia = await CrearMateriaAsync(nombre);
            var tema = await CrearTemaAsync(materia.Id, $"{nombre} tema");
            for (var i = 0; i < 10; i++)
                await CrearTarjetaAsync(tema, _ahora.AddDays(-1));
        }

        var cola = await _servicio.GetDueAsync();

        Assert.Equal(30, cola.Count);
        var cambiosDeMateria = cola
            .Zip(cola.Skip(1), (anterior, siguiente) => anterior.SubjectName != siguiente.SubjectName)
            .Count(cambio => cambio);
        Assert.True(cambiosDeMateria > 2,
            $"La cola quedó agrupada por materia ({cambiosDeMateria} cambios); debe estar barajada.");
    }

    // ---------- Helpers de siembra (datos [TEST]) ----------

    private async Task<Subject> CrearMateriaAsync(string nombre)
    {
        var materia = new Subject { Id = Guid.NewGuid(), Name = nombre, CreatedAt = _ahora };
        _contexto.Subjects.Add(materia);
        await _contexto.SaveChangesAsync();
        return materia;
    }

    private async Task<Topic> CrearTemaAsync(Guid materiaId, string nombre)
    {
        var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materiaId, Name = nombre, CreatedAt = _ahora };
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
            CreatedAt = _ahora,
        };
        var tarjeta = new Card
        {
            Id = Guid.NewGuid(),
            NoteId = nota.Id,
            Question = "[TEST] pregunta",
            Answer = "[TEST] respuesta",
            CreatedAt = _ahora,
            // La cola de repaso solo trae tarjetas APROBADAS (change
            // separar-practica-y-repaso-espaciado); el material de repaso de estas
            // pruebas nace aprobado, como lo deja el backfill.
            ApprovedAt = _ahora,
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
