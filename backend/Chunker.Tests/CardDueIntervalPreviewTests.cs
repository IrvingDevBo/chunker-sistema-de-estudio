using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Chunker.Tests.Fakes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// CONCEPTO: intervalo previsto en la cola de repaso (change polish-ui-and-ux, D4).
/// POR QUÉ: en tarjetas NUEVAS (menos de 3 repeticiones) ver "Bien = 1 día" enseña a
/// calibrar la autoevaluación; en las maduras sería ruido. El cálculo vive en el
/// servidor (clonando la agenda y aplicando Sm2Scheduler.Apply) para que el previsto
/// coincida POR CONSTRUCCIÓN con lo que pasa al calificar, sin duplicar SM-2 en TypeScript.
/// SQLite en memoria como en la caracterización de la cola (la consulta usa joins reales).
/// </summary>
public class CardDueIntervalPreviewTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;
    private readonly CardService _servicio;
    private readonly DateTime _ahora = DateTime.UtcNow;

    public CardDueIntervalPreviewTests()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();
        _contexto = new ChunkerDbContext(new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(_conexion).Options);
        _contexto.Database.EnsureCreated();
        _servicio = new CardService(
            cards: new CardRepository(_contexto), notes: null!,
            study: new FakeStudyRepositoryParaSugerencias(), topics: null!, subjects: new FakeRepository<Subject>(), schedules: null!,
            logs: null!, unitOfWork: null!, createValidator: null!, updateValidator: null!,
            reviewValidator: null!, loteValidator: null!);
    }

    public void Dispose()
    {
        _contexto.Dispose();
        _conexion.Dispose();
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(7, false)]
    public async Task Marca_IsNew_Solo_Con_Menos_De_3_Repeticiones_Y_Trae_Preview_Solo_En_Nuevas(int repeticiones, bool esperadaNueva)
    {
        await SembrarAsync(repeticiones, interval: repeticiones * 3);

        var tarjeta = Assert.Single(await _servicio.GetDueAsync());

        Assert.Equal(esperadaNueva, tarjeta.IsNew);
        Assert.Equal(esperadaNueva, tarjeta.IntervalPreview is not null);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 6)]
    [InlineData(2, 12)]
    public async Task El_Preview_Coincide_Con_El_Intervalo_Real_Tras_Calificar(int repeticiones, int interval)
    {
        var agenda = await SembrarAsync(repeticiones, interval);
        var tarjeta = Assert.Single(await _servicio.GetDueAsync());
        var preview = tarjeta.IntervalPreview!;

        int Real(Grade g)
        {
            var copia = new ReviewSchedule
            {
                Interval = agenda.Interval, EaseFactor = agenda.EaseFactor,
                Repetitions = agenda.Repetitions, NextReview = agenda.NextReview
            };
            Sm2Scheduler.Apply(copia, g, _ahora);
            return copia.Interval;
        }

        Assert.Equal(Real(Grade.Again), preview.Again);
        Assert.Equal(Real(Grade.Hard), preview.Hard);
        Assert.Equal(Real(Grade.Good), preview.Good);
        Assert.Equal(Real(Grade.Easy), preview.Easy);
    }

    [Fact]
    public async Task Armar_El_Preview_No_Muta_La_Agenda_Persistida()
    {
        var agenda = await SembrarAsync(0, 0);

        await _servicio.GetDueAsync();

        var guardada = await _contexto.ReviewSchedules.AsNoTracking().SingleAsync(s => s.Id == agenda.Id);
        Assert.Equal(0, guardada.Repetitions);
        Assert.Null(guardada.LastResult);
    }

    private async Task<ReviewSchedule> SembrarAsync(int repeticiones, int interval)
    {
        var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", CreatedAt = _ahora };
        var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Tema", CreatedAt = _ahora };
        var nota = new Note { Id = Guid.NewGuid(), TopicId = tema.Id, Title = "[TEST] Nota", Body = "[TEST] cuerpo", CreatedAt = _ahora };
        var tarjeta = new Card
        {
            Id = Guid.NewGuid(), NoteId = nota.Id, Question = "[TEST] p", Answer = "[TEST] r",
            CreatedAt = _ahora, ApprovedAt = _ahora
        };
        var agenda = new ReviewSchedule
        {
            Id = Guid.NewGuid(), CardId = tarjeta.Id, Interval = interval, Repetitions = repeticiones,
            EaseFactor = 2.5, NextReview = _ahora.AddDays(-1)
        };
        _contexto.Subjects.Add(materia);
        _contexto.Topics.Add(tema);
        _contexto.Notes.Add(nota);
        _contexto.Cards.Add(tarjeta);
        _contexto.ReviewSchedules.Add(agenda);
        await _contexto.SaveChangesAsync();
        return agenda;
    }
}
