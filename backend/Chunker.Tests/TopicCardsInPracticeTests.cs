using Chunker.Application.Services;
using Chunker.Application.Validators;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Spec study-phases "El tema muestra cuántas tarjetas tiene en práctica": el tema
/// expone cuántas de sus tarjetas están EN PRÁCTICA (ApprovedAt nulo), para que el
/// usuario vea que hay material sin aprobar. Un tema con aprobadas y en práctica a
/// la vez reporta solo las que están en práctica.
/// </summary>
public class TopicCardsInPracticeTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;

    public TopicCardsInPracticeTests()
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

    private TopicService Servicio() => new(
        topics: new Repository<Topic>(_contexto),
        subjects: new Repository<Subject>(_contexto),
        cards: new CardRepository(_contexto),
        schedules: new Repository<ReviewSchedule>(_contexto),
        unitOfWork: _contexto,
        createValidator: new CreateTopicValidator(),
        updateValidator: new UpdateTopicValidator());

    [Fact]
    public async Task Tema_Mezclado_Reporta_Solo_Las_En_Practica()
    {
        var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", CreatedAt = DateTime.UtcNow };
        var mezclado = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Mezclado", CreatedAt = DateTime.UtcNow };
        var todoAprobado = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Todo aprobado", CreatedAt = DateTime.UtcNow };
        _contexto.AddRange(materia, mezclado, todoAprobado);
        await _contexto.SaveChangesAsync();

        for (var i = 0; i < 8; i++) await SembrarTarjetaAsync(mezclado.Id, approved: true);
        for (var i = 0; i < 3; i++) await SembrarTarjetaAsync(mezclado.Id, approved: false);
        for (var i = 0; i < 5; i++) await SembrarTarjetaAsync(todoAprobado.Id, approved: true);

        var temas = await Servicio().GetBySubjectAsync(materia.Id);

        Assert.Equal(3, temas.Single(t => t.Id == mezclado.Id).CardsInPractice);
        Assert.Equal(0, temas.Single(t => t.Id == todoAprobado.Id).CardsInPractice);
    }

    private async Task SembrarTarjetaAsync(Guid temaId, bool approved)
    {
        var nota = new Note { Id = Guid.NewGuid(), TopicId = temaId, Title = "[TEST] Nota", Body = "x", CreatedAt = DateTime.UtcNow };
        var card = new Card { Id = Guid.NewGuid(), NoteId = nota.Id, Question = "[TEST] q", Answer = "[TEST] a", CreatedAt = DateTime.UtcNow, ApprovedAt = approved ? DateTime.UtcNow : null };
        _contexto.Notes.Add(nota);
        _contexto.Cards.Add(card);
        await _contexto.SaveChangesAsync();
    }
}
