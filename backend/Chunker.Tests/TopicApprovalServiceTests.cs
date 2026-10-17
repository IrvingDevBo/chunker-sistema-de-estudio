using Chunker.Application.Services;
using Chunker.Application.Validators;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Spec study-phases: aprobar un tema y devolverlo a la práctica. El estado vive
/// en la TARJETA (ApprovedAt); la acción se ejerce sobre el TEMA y alcanza a sus
/// tarjetas en práctica.
///
/// SQLite real: aprobar MUTA Card.ApprovedAt y la agenda, y la invariante es que
/// la persistencia quede bien; se relee desde un contexto nuevo.
/// </summary>
public class TopicApprovalServiceTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;
    private Guid _temaId;

    public TopicApprovalServiceTests()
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
    public async Task Aprobar_Sella_Las_En_Practica_Y_Respeta_Las_Ya_Aprobadas()
    {
        var yaAprobada = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var practica1 = await SembrarTarjetaAsync(approvedAt: null, nextReview: DateTime.UtcNow.AddDays(-5), interval: 0, reps: 0, last: null);
        var practica2 = await SembrarTarjetaAsync(approvedAt: null, nextReview: DateTime.UtcNow.AddDays(-5), interval: 0, reps: 0, last: null);
        var aprobada = await SembrarTarjetaAsync(approvedAt: yaAprobada, nextReview: DateTime.UtcNow.AddDays(3), interval: 6, reps: 2, last: "bien");

        var antes = DateTime.UtcNow;
        await Servicio().ApproveAsync(_temaId);
        var despues = DateTime.UtcNow;

        Assert.InRange((await ReleerTarjetaAsync(practica1)).ApprovedAt!.Value, antes, despues);
        Assert.InRange((await ReleerTarjetaAsync(practica2)).ApprovedAt!.Value, antes, despues);
        Assert.Equal(yaAprobada, (await ReleerTarjetaAsync(aprobada)).ApprovedAt);
    }

    [Fact]
    public async Task Aprobar_Resiembra_Solo_Las_Sin_Historial_Sin_Fabricar_Calificaciones()
    {
        var sinHistorial = await SembrarTarjetaAsync(approvedAt: null, nextReview: DateTime.UtcNow.AddDays(-21), interval: 0, reps: 0, last: null);
        var conHistorialNext = DateTime.UtcNow.AddDays(4);
        var conHistorial = await SembrarTarjetaAsync(approvedAt: null, nextReview: conHistorialNext, interval: 6, reps: 2, last: "bien", ease: 2.3);

        var antes = DateTime.UtcNow;
        await Servicio().ApproveAsync(_temaId);
        var despues = DateTime.UtcNow;

        // Sin historial: el próximo repaso se ancla a la fecha de aprobación (ya no 3 semanas atrás).
        var agendaSin = await ReleerAgendaAsync(sinHistorial);
        Assert.InRange(agendaSin.NextReview, antes, despues);
        Assert.Equal(0, agendaSin.Repetitions);

        // Con historial: intervalo, factor y próximo repaso intactos.
        var agendaCon = await ReleerAgendaAsync(conHistorial);
        Assert.Equal(6, agendaCon.Interval);
        Assert.Equal(2.3, agendaCon.EaseFactor);
        Assert.Equal(2, agendaCon.Repetitions);
        Assert.Equal(conHistorialNext, agendaCon.NextReview);

        // Ninguna gana calificaciones en el historial.
        Assert.Equal(0, await ContarLogsAsync());
    }

    [Fact]
    public async Task Devolver_A_La_Practica_Pone_ApprovedAt_Nulo_Y_Conserva_El_Progreso()
    {
        var next = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        var card = await SembrarTarjetaAsync(approvedAt: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            nextReview: next, interval: 15, reps: 3, last: "bien", ease: 2.6);

        await Servicio().ReturnToPracticeAsync(_temaId);

        Assert.Null((await ReleerTarjetaAsync(card)).ApprovedAt);
        var agenda = await ReleerAgendaAsync(card);
        Assert.Equal(15, agenda.Interval);
        Assert.Equal(2.6, agenda.EaseFactor);
        Assert.Equal(3, agenda.Repetitions);
        Assert.Equal(next, agenda.NextReview);
    }

    // ---------------- Siembra y relectura ----------------

    private async Task<Guid> SembrarTarjetaAsync(
        DateTime? approvedAt, DateTime nextReview, int interval, int reps, string? last, double ease = 2.5)
    {
        if (_temaId == Guid.Empty)
        {
            var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", CreatedAt = DateTime.UtcNow };
            var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Tema", CreatedAt = DateTime.UtcNow };
            _contexto.Subjects.Add(materia);
            _contexto.Topics.Add(tema);
            await _contexto.SaveChangesAsync();
            _temaId = tema.Id;
        }

        var nota = new Note { Id = Guid.NewGuid(), TopicId = _temaId, Title = "[TEST] Nota", Body = "x", CreatedAt = DateTime.UtcNow };
        var card = new Card { Id = Guid.NewGuid(), NoteId = nota.Id, Question = "[TEST] q", Answer = "[TEST] a", CreatedAt = DateTime.UtcNow, ApprovedAt = approvedAt };
        _contexto.Notes.Add(nota);
        _contexto.Cards.Add(card);
        _contexto.ReviewSchedules.Add(new ReviewSchedule
        {
            Id = Guid.NewGuid(),
            CardId = card.Id,
            Interval = interval,
            EaseFactor = ease,
            Repetitions = reps,
            NextReview = nextReview,
            LastResult = last,
        });
        await _contexto.SaveChangesAsync();
        return card.Id;
    }

    private async Task<Card> ReleerTarjetaAsync(Guid cardId)
    {
        using var fresco = NuevoContexto();
        return await fresco.Cards.AsNoTracking().FirstAsync(c => c.Id == cardId);
    }

    private async Task<ReviewSchedule> ReleerAgendaAsync(Guid cardId)
    {
        using var fresco = NuevoContexto();
        return await fresco.ReviewSchedules.AsNoTracking().FirstAsync(s => s.CardId == cardId);
    }

    private async Task<int> ContarLogsAsync()
    {
        using var fresco = NuevoContexto();
        return await fresco.ReviewLogs.CountAsync();
    }

    private ChunkerDbContext NuevoContexto() =>
        new(new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(_conexion).Options);
}
