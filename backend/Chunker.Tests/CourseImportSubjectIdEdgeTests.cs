using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Tests.Fakes;

namespace Chunker.Tests;

/// <summary>
/// Pasada independiente (modo B): importar con <c>subjectId</c> forzado. Casos borde: tipo de la
/// materia destino, reutilización de tema, repetición del mismo archivo y rechazos sin escrituras.
/// Fakes en memoria, datos [TEST].
/// </summary>
public class CourseImportSubjectIdEdgeTests
{
    private static string Fecha(int d) => DateTime.UtcNow.Date.AddDays(d).ToString("yyyy-MM-dd");

    private static string Curso(string tipo, string tema = "T") =>
        "---\nmateria: [TEST] Archivo\n" + $"tipo: {tipo}\n" +
        (tipo == "Estudio" ? $"fecha-estudio: {Fecha(-2)}\n" : "") +
        "---\n" + $"## Tema: {tema}\n### Nota: N\nCuerpo.\n#flashcards\n¿P? :: R\n";

    private sealed class Esc
    {
        public FakeRepository<Subject> Subjects { get; } = new();
        public FakeRepository<Topic> Topics { get; } = new();
        public FakeRepository<Note> Notes { get; } = new();
        public FakeRepository<Card> Cards { get; } = new();
        public FakeRepository<ReviewSchedule> Schedules { get; } = new();
        public FakeUnitOfWork Uow { get; } = new();
        public CourseImportService Svc { get; }
        public Esc() => Svc = new(Subjects, Topics, Notes, Cards, Schedules, Uow);

        public async Task<Subject> DestinoAsync(SubjectType tipo)
        {
            var s = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Destino", Type = tipo, CreatedAt = DateTime.UtcNow };
            await Subjects.AddAsync(s);
            return s;
        }
    }

    [Fact]
    public async Task Archivo_De_Trabajo_En_Materia_Destino_No_Crea_Tarjetas_Ni_Agendas()
    {
        var e = new Esc();
        var destino = await e.DestinoAsync(SubjectType.Study);
        var r = await e.Svc.ImportCourseAsync(Curso("Trabajo"), destino.Id);
        Assert.True(r.Accepted);
        Assert.Equal(1, r.NotesCreated);
        Assert.Equal(0, r.CardsCreated);
        Assert.Empty(e.Cards.Items);
        Assert.Empty(e.Schedules.Items);
    }

    // BUG CANDIDATO: el servicio decide "esEstudio" por el tipo del ARCHIVO, no por el de la materia
    // destino. Importar un archivo de Estudio sobre una materia de Trabajo crea tarjetas y agendas en
    // una materia que, por spec, no usa repetición espaciada.
    [Fact]
    public async Task Archivo_De_Estudio_Sobre_Materia_Destino_De_Trabajo_No_Crea_Tarjetas()
    {
        var e = new Esc();
        var destino = await e.DestinoAsync(SubjectType.Work);
        var r = await e.Svc.ImportCourseAsync(Curso("Estudio"), destino.Id);
        Assert.Equal(0, r.CardsCreated);
        Assert.Empty(e.Cards.Items);
        Assert.Empty(e.Schedules.Items);
    }

    [Fact]
    public async Task Tema_Existente_En_La_Materia_Destino_Se_Reutiliza()
    {
        var e = new Esc();
        var destino = await e.DestinoAsync(SubjectType.Study);
        await e.Topics.AddAsync(new Topic { Id = Guid.NewGuid(), SubjectId = destino.Id, Name = "T", CreatedAt = DateTime.UtcNow });

        var r = await e.Svc.ImportCourseAsync(Curso("Estudio", "T"), destino.Id);

        Assert.Equal(0, r.TopicsCreated);
        Assert.Single(e.Topics.Items);
        Assert.Equal(1, r.NotesCreated);
    }

    [Fact]
    public async Task Tema_Homonimo_De_Otra_Materia_No_Se_Reutiliza()
    {
        var e = new Esc();
        var destino = await e.DestinoAsync(SubjectType.Study);
        await e.Topics.AddAsync(new Topic { Id = Guid.NewGuid(), SubjectId = Guid.NewGuid(), Name = "T", CreatedAt = DateTime.UtcNow });

        var r = await e.Svc.ImportCourseAsync(Curso("Estudio", "T"), destino.Id);

        Assert.Equal(1, r.TopicsCreated);
        Assert.Equal(2, e.Topics.Items.Count);
        Assert.Contains(e.Topics.Items, t => t.SubjectId == destino.Id);
    }

    [Fact]
    public async Task Importar_Dos_Veces_Reutiliza_Tema_Y_Duplica_Notas_Documentado()
    {
        // Contrato actual (igual que sin subjectId): las notas son SIEMPRE nuevas, el tema se reutiliza.
        var e = new Esc();
        var destino = await e.DestinoAsync(SubjectType.Study);
        var md = Curso("Estudio");
        await e.Svc.ImportCourseAsync(md, destino.Id);
        var r2 = await e.Svc.ImportCourseAsync(md, destino.Id);

        Assert.Single(e.Topics.Items);
        Assert.Equal(0, r2.TopicsCreated);
        Assert.Equal(2, e.Notes.Items.Count);
        Assert.Single(e.Subjects.Items);
    }

    [Fact]
    public async Task Con_SubjectId_Guid_Empty_Se_Rechaza_Sin_Escribir()
    {
        var e = new Esc();
        var r = await e.Svc.ImportCourseAsync(Curso("Estudio"), Guid.Empty);
        Assert.False(r.Accepted);
        Assert.Empty(e.Topics.Items);
        Assert.Equal(0, e.Uow.SaveChangesCalls);
    }

    [Fact]
    public async Task Confirma_Una_Sola_Vez_Con_SubjectId()
    {
        var e = new Esc();
        var destino = await e.DestinoAsync(SubjectType.Study);
        await e.Svc.ImportCourseAsync(Curso("Estudio"), destino.Id);
        Assert.Equal(1, e.Uow.SaveChangesCalls); // atomicidad: un único SaveChanges al final
    }
}
