using Chunker.Application.DTOs.ReviewMixes;
using Chunker.Application.Services;
using Chunker.Application.Validators;
using Chunker.Domain.Entities;
using Chunker.Tests.Fakes;
using FluentValidation;

namespace Chunker.Tests;

/// <summary>
/// Tarea 4.2 (ROJO): tests de SERVICIO de las mezclas guardadas (<see cref="ReviewMixService"/>).
/// Cubren crear (nombre + materias), listar (nombre y materias) y borrar (la mezcla deja de
/// listarse y NO toca materias).
///
/// CONCEPTO: test de comportamiento con FAKES en memoria (sin base de datos). Aísla la lógica del
/// servicio: el test decide qué devuelve el repositorio y verifica las reglas de Application.
/// POR QUÉ: la persistencia real (puente, cascada, integridad) se prueba en 4.4/4.5 y en el
/// esquema (ReviewMixSchemaTests); aquí solo importa que el servicio aplique las reglas.
///
/// CONTRATO ASUMIDO (todavía NO existe; se implementa en 4.3):
/// - <c>new ReviewMixService(IReviewMixRepository mixes, IRepository&lt;Subject&gt; subjects,
///   IUnitOfWork unitOfWork, IValidator&lt;CreateReviewMixDto&gt; createValidator)</c>
///   (sin repositorio de tarjetas: el servicio no las usa. Que el borrado no toque tarjetas se afirma
///   sobre el ESTADO del fake de tarjetas del escenario, no inyectándolo en el servicio.)
/// - <c>CreateReviewMixDto(string Name, IReadOnlyList&lt;Guid&gt; SubjectIds)</c>
/// - <c>ReviewMixDto(Guid Id, string Name, IReadOnlyList&lt;Guid&gt; SubjectIds)</c>
/// - <c>CreateReviewMixValidator</c>: nombre obligatorio.
/// - Materias inexistentes → <see cref="ValidationException"/>, y no se crea nada.
/// </summary>
public class ReviewMixServiceTests
{
    // ---------- Crear + listar ----------

    [Fact]
    public async Task Crear_Una_Mezcla_Con_Nombre_Y_Materias_Y_Listarla_Devuelve_Nombre_Y_Materias()
    {
        var escenario = new Escenario();
        var materiaA = escenario.Materia("[TEST] Materia A");
        var materiaB = escenario.Materia("[TEST] Materia B");
        var servicio = escenario.Servicio();

        var creada = await servicio.CreateAsync(
            new CreateReviewMixDto("[TEST] Programación", new[] { materiaA.Id, materiaB.Id }));

        var lista = await servicio.ListAsync();

        // CONCEPTO: una mezcla es una selección reutilizable: se lista con su nombre y sus materias.
        var mezcla = Assert.Single(lista);
        Assert.Equal(creada.Id, mezcla.Id);
        Assert.Equal("[TEST] Programación", mezcla.Name);
        Assert.Equal(IdsOrdenados(materiaA.Id, materiaB.Id), IdsOrdenados(mezcla.SubjectIds.ToArray()));
    }

    // ---------- Borrar ----------

    [Fact]
    public async Task Borrar_Una_Mezcla_La_Quita_De_La_Lista_Y_No_Toca_Sus_Materias()
    {
        // CONCEPTO: el borrado de la mezcla es independiente de las materias (D5: la mezcla solo
        // guarda una ELECCIÓN). Por eso las materias sembradas deben seguir existiendo tal cual.
        var escenario = new Escenario();
        var materiaA = escenario.Materia("[TEST] Materia A");
        var materiaB = escenario.Materia("[TEST] Materia B");
        var servicio = escenario.Servicio();
        var creada = await servicio.CreateAsync(
            new CreateReviewMixDto("[TEST] Programación", new[] { materiaA.Id, materiaB.Id }));

        await servicio.DeleteAsync(creada.Id);

        Assert.Empty(await servicio.ListAsync());

        // Las materias que incluía siguen intactas (mismos ids, mismo nombre, sin borrar).
        Assert.Equal(2, escenario.Materias.Items.Count);
        Assert.Contains(escenario.Materias.Items, m => m.Id == materiaA.Id && m.Name == "[TEST] Materia A");
        Assert.Contains(escenario.Materias.Items, m => m.Id == materiaB.Id && m.Name == "[TEST] Materia B");
    }

    [Fact]
    public async Task Borrar_Una_Mezcla_No_Toca_Las_Tarjetas_De_Sus_Materias()
    {
        // CONCEPTO: borrar la mezcla es un preset que desaparece; el contenido de estudio (tarjetas)
        // NO es parte de la mezcla. Este test lo fija: después del borrado, las tarjetas de una
        // materia de la mezcla siguen existiendo con sus mismos datos.
        // POR QUÉ: la cascada de la BD solo llega a la puente; si el servicio alguna vez borrara
        // tarjetas (o la cascada se mal configurara), este test lo detecta.
        var escenario = new Escenario();
        var materiaA = escenario.Materia("[TEST] Materia A");
        var tarjeta = escenario.SembrarTarjeta(materiaA, "[TEST] ¿Qué es un intervalo?", "[TEST] Un lapso de tiempo");
        var servicio = escenario.Servicio();
        var creada = await servicio.CreateAsync(
            new CreateReviewMixDto("[TEST] Programación", new[] { materiaA.Id }));

        await servicio.DeleteAsync(creada.Id);

        Assert.Empty(await servicio.ListAsync());
        Assert.Single(escenario.Tarjetas.Items);
        Assert.Contains(escenario.Tarjetas.Items, c =>
            c.Id == tarjeta.Id
            && c.NoteId == tarjeta.NoteId
            && c.Question == "[TEST] ¿Qué es un intervalo?"
            && c.Answer == "[TEST] Un lapso de tiempo");
    }

    // ---------- Reglas de creación ----------

    [Fact]
    public async Task Crear_Con_Nombre_Vacio_Lanza_Validacion_Y_No_Guarda_Nada()
    {
        var escenario = new Escenario();
        var materia = escenario.Materia("[TEST] Materia A");
        var servicio = escenario.Servicio();

        await Assert.ThrowsAsync<ValidationException>(() =>
            servicio.CreateAsync(new CreateReviewMixDto("   ", new[] { materia.Id })));

        Assert.Empty(await servicio.ListAsync());
    }

    [Fact]
    public async Task Crear_Con_Una_Materia_Inexistente_Lanza_Validacion_Y_No_Guarda_Nada()
    {
        // CONCEPTO: integridad a nivel de aplicación: el id de materia debe existir ANTES de guardar,
        // así una mezcla nunca apunta a una materia fantasma.
        var escenario = new Escenario();
        escenario.Materia("[TEST] Materia A");
        var servicio = escenario.Servicio();

        await Assert.ThrowsAsync<ValidationException>(() =>
            servicio.CreateAsync(new CreateReviewMixDto("[TEST] Mezcla", new[] { Guid.NewGuid() })));

        Assert.Empty(await servicio.ListAsync());
    }

    // ---------- Helpers ----------

    /// <summary>Ids ordenados: la comparación no depende del orden en que se guardaron las materias.</summary>
    private static Guid[] IdsOrdenados(params Guid[] ids) => ids.OrderBy(id => id).ToArray();

    /// <summary>
    /// Escenario en memoria: materias y mezclas sembradas en fakes; el servicio se arma con ellos.
    /// </summary>
    private sealed class Escenario
    {
        private readonly FakeRepository<Subject> _materias = new();
        private readonly FakeRepository<Topic> _temas = new();
        private readonly FakeReviewMixRepository _mezclas = new();
        private readonly FakeCardRepositoryParaSugerencias _tarjetas = new();
        private readonly FakeUnitOfWork _uow = new();

        public FakeRepository<Subject> Materias => _materias;
        public FakeCardRepositoryParaSugerencias Tarjetas => _tarjetas;

        public Subject Materia(string nombre)
        {
            var materia = new Subject { Id = Guid.NewGuid(), Name = nombre, Type = SubjectType.Study };
            _materias.Items.Add(materia);
            return materia;
        }

        /// <summary>Cadena real materia → tema → nota → tarjeta, para que la tarjeta pertenezca a la materia.</summary>
        public Card SembrarTarjeta(Subject materia, string pregunta, string respuesta)
        {
            var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Subject = materia, Name = "[TEST] Tema" };
            var nota = new Note { Id = Guid.NewGuid(), TopicId = tema.Id, Topic = tema, Title = "[TEST] Nota" };
            var tarjeta = new Card
            {
                Id = Guid.NewGuid(),
                NoteId = nota.Id,
                Note = nota,
                Question = pregunta,
                Answer = respuesta,
                CreatedAt = DateTime.UtcNow,
            };
            _tarjetas.Items.Add(tarjeta);
            return tarjeta;
        }

        public IReviewMixService Servicio() => new ReviewMixService(
            _mezclas,
            _materias,
            _temas,
            _uow,
            new CreateReviewMixValidator());
    }
}
