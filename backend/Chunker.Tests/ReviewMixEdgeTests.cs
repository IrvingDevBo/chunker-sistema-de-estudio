using Chunker.Application.Common.Exceptions;
using Chunker.Application.DTOs.ReviewMixes;
using Chunker.Application.Services;
using Chunker.Application.Validators;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Tests.Fakes;
using FluentValidation;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Pasada de refuerzo del tester (modo B) sobre las mezclas guardadas: duplicados, nombres con espacios
/// y longitud, borrado de inexistente, y cascada de la tabla puente cuando se borra una materia (FK de
/// la migración AddReviewMixes). Servicio con fakes; la cascada, con SQLite real.
/// </summary>
public class ReviewMixEdgeTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;

    public ReviewMixEdgeTests()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();
        _contexto = new ChunkerDbContext(new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(_conexion).Options);
        _contexto.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _contexto.Dispose();
        _conexion.Dispose();
    }

    [Fact]
    public async Task Ids_Repetidos_En_SubjectIds_Se_Guardan_Una_Sola_Vez()
    {
        // El puente tiene clave compuesta (mezcla, materia): un repetido rompería el guardado. Se deduplica.
        var materias = new FakeRepository<Subject>();
        var a = Materia(materias, "[TEST] A");
        var b = Materia(materias, "[TEST] B");
        var servicio = Servicio(materias, new FakeReviewMixRepository());

        var creada = await servicio.CreateAsync(new CreateReviewMixDto("[TEST] Dup", new[] { a.Id, a.Id, b.Id }));

        Assert.Equal(2, creada.SubjectIds.Count);
        Assert.Equal(new HashSet<Guid> { a.Id, b.Id }, creada.SubjectIds.ToHashSet());
    }

    [Fact]
    public async Task Nombre_Con_Espacios_Alrededor_Se_Guarda_Recortado()
    {
        var materias = new FakeRepository<Subject>();
        var a = Materia(materias, "[TEST] A");
        var servicio = Servicio(materias, new FakeReviewMixRepository());

        var creada = await servicio.CreateAsync(new CreateReviewMixDto("   [TEST] Prog   ", new[] { a.Id }));

        Assert.Equal("[TEST] Prog", creada.Name);
    }

    [Fact]
    public async Task Nombre_Solo_Espacios_Es_Invalido()
    {
        var materias = new FakeRepository<Subject>();
        var a = Materia(materias, "[TEST] A");
        var servicio = Servicio(materias, new FakeReviewMixRepository());

        await Assert.ThrowsAsync<ValidationException>(() =>
            servicio.CreateAsync(new CreateReviewMixDto("     ", new[] { a.Id })));
        Assert.Empty(await servicio.ListAsync());
    }

    [Fact]
    public async Task Nombre_De_Cien_Caracteres_Es_Valido_Y_De_Ciento_Uno_Es_Invalido()
    {
        var materias = new FakeRepository<Subject>();
        var a = Materia(materias, "[TEST] A");
        var servicio = Servicio(materias, new FakeReviewMixRepository());

        var justo = new string('x', 100);
        var pasado = new string('x', 101);

        await servicio.CreateAsync(new CreateReviewMixDto(justo, new[] { a.Id }));
        await Assert.ThrowsAsync<ValidationException>(() =>
            servicio.CreateAsync(new CreateReviewMixDto(pasado, new[] { a.Id })));
        Assert.Single(await servicio.ListAsync());
    }

    [Fact]
    public async Task Borrar_Una_Mezcla_Inexistente_Lanza_NotFound()
    {
        var servicio = Servicio(new FakeRepository<Subject>(), new FakeReviewMixRepository());

        await Assert.ThrowsAsync<NotFoundException>(() => servicio.DeleteAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Materia_Repetida_Con_Una_Inexistente_Sigue_Lanzando_Validacion_Y_No_Guarda()
    {
        // Tras deduplicar, [A, A, inexistente] son 2 ids distintos y 1 existente: debe fallar, no guardar a medias.
        var materias = new FakeRepository<Subject>();
        var a = Materia(materias, "[TEST] A");
        var mezclas = new FakeReviewMixRepository();
        var servicio = Servicio(materias, mezclas);

        await Assert.ThrowsAsync<ValidationException>(() =>
            servicio.CreateAsync(new CreateReviewMixDto("[TEST] Mix", new[] { a.Id, a.Id, Guid.NewGuid() })));
        Assert.Empty(await servicio.ListAsync());
    }

    [Fact]
    public async Task Borrar_Una_Materia_Quita_Su_Fila_Del_Puente_Y_La_Mezcla_Sobrevive()
    {
        // FK ON DELETE CASCADE de ReviewMixSubjects → Subjects: la mezcla no queda con ids colgados,
        // y la mezcla en sí no desaparece porque se borró una de sus materias.
        var a = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Cascada A", Type = SubjectType.Study, CreatedAt = DateTime.UtcNow };
        var b = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Cascada B", Type = SubjectType.Study, CreatedAt = DateTime.UtcNow };
        var mezcla = new ReviewMix
        {
            Id = Guid.NewGuid(),
            Name = "[TEST] Mezcla cascada",
            Subjects = new List<ReviewMixSubject>
            {
                new() { SubjectId = a.Id },
                new() { SubjectId = b.Id },
            },
        };
        _contexto.Subjects.AddRange(a, b);
        _contexto.ReviewMixes.Add(mezcla);
        await _contexto.SaveChangesAsync();

        // Borrado a nivel de BD (sin que EF orqueste la cascada), para probar la FK real.
        _contexto.ChangeTracker.Clear();
        await _contexto.Subjects.Where(s => s.Id == a.Id).ExecuteDeleteAsync();

        var filasPuente = await _contexto.ReviewMixSubjects.Where(r => r.ReviewMixId == mezcla.Id).ToListAsync();
        Assert.Single(filasPuente);
        Assert.Equal(b.Id, filasPuente[0].SubjectId);
        Assert.True(await _contexto.ReviewMixes.AnyAsync(m => m.Id == mezcla.Id));
        Assert.True(await _contexto.Subjects.AnyAsync(s => s.Id == b.Id));
    }

    // ------------------------------ ayudas ------------------------------

    private static Subject Materia(FakeRepository<Subject> repo, string nombre)
    {
        var materia = new Subject { Id = Guid.NewGuid(), Name = nombre, Type = SubjectType.Study };
        repo.Items.Add(materia);
        return materia;
    }

    private static IReviewMixService Servicio(FakeRepository<Subject> materias, FakeReviewMixRepository mezclas) =>
        new ReviewMixService(mezclas, materias, new FakeRepository<Topic>(), new FakeUnitOfWork(), new CreateReviewMixValidator());
}
