using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Delta study-phases (polish-ui-and-ux, D14): la lista de temas que usa Practicar
/// expone el total de tarjetas y cuántas están en práctica, para mostrar el estado
/// del tema y avisar cuando la ronda pedida supera las tarjetas disponibles.
/// </summary>
public class HardStartTopicCardCountsTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;

    public HardStartTopicCardCountsTests()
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
    public async Task Tema_Reporta_Total_De_Tarjetas_Y_Las_En_Practica()
    {
        var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", CreatedAt = DateTime.UtcNow };
        var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Tema", CreatedAt = DateTime.UtcNow };
        _contexto.AddRange(materia, tema);
        await _contexto.SaveChangesAsync();
        for (var i = 0; i < 4; i++) await SembrarAsync(tema.Id, approved: true);
        for (var i = 0; i < 2; i++) await SembrarAsync(tema.Id, approved: false);

        var temas = await new StudyRepository(_contexto).GetTopicsByDifficultyAsync();

        var dto = temas.Single(t => t.TopicId == tema.Id);
        Assert.Equal(6, dto.Cards);
        Assert.Equal(2, dto.CardsInPractice);
    }

    private async Task SembrarAsync(Guid temaId, bool approved)
    {
        var nota = new Note { Id = Guid.NewGuid(), TopicId = temaId, Title = "[TEST] Nota", Body = "x", CreatedAt = DateTime.UtcNow };
        var card = new Card { Id = Guid.NewGuid(), NoteId = nota.Id, Question = "[TEST] q", Answer = "[TEST] a", CreatedAt = DateTime.UtcNow, ApprovedAt = approved ? DateTime.UtcNow : null };
        _contexto.Notes.Add(nota);
        _contexto.Cards.Add(card);
        await _contexto.SaveChangesAsync();
    }
}
