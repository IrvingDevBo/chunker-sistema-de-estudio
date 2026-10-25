using Chunker.Application.DTOs.Rounds;
using Chunker.Application.Services;
using Chunker.Application.Validators;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// CARACTERIZACIÓN (nace VERDE) de la invariante central de la fase de PRÁCTICA
/// ("Practicar y mejorar tarjetas"): responder una tarjeta en una ronda NO toca
/// su agenda de repaso (ReviewSchedule) ni agrega filas a ReviewLog.
///
/// POR QUÉ este test existe (change separar-practica-y-repaso-espaciado, grupo 1):
/// la mitad del modelo de dos fases ya está en el código —RoundService nunca
/// aplica SM-2— pero era una propiedad accidental, sin test. El change construye
/// la separación de las dos fases SOBRE esta invariante, así que primero se fija
/// como REQUISITO con test. Cubre los tres escenarios de la spec study-phases:
/// "Fallar en la práctica no adelanta el repaso", "Acertar en la práctica no
/// alarga el intervalo" y "Practicar el mismo tema dos veces en un día".
///
/// POR QUÉ SQLite real y no fakes: la invariante es que la PERSISTENCIA no cambia;
/// un fake en memoria no probaría que SaveChanges no escribió la agenda. Se relee
/// la agenda desde un contexto NUEVO para no leer el estado rastreado en memoria.
/// </summary>
public class PracticaNoTocaAgendaTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;
    private static readonly DateTime Ahora = new(2026, 10, 15, 12, 0, 0, DateTimeKind.Utc);

    public PracticaNoTocaAgendaTests()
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
    public async Task Fallar_En_La_Practica_No_Adelanta_El_Repaso()
    {
        var card = await SembrarTarjetaConAgendaAsync(proximoRepaso: Ahora.AddDays(6), intervalo: 6, ease: 2.3, repeticiones: 2, ultimoResultado: "bien");
        var ronda = await SembrarRondaAsync(card.Id);

        await ServicioDeRondas().SaveAnswerAsync(ronda.Id, new SaveAnswerDto(card.Id, "mi intento", Result: "Falle"));
        await ServicioDeRondas().CerrarAsync(ronda.Id);

        await AssertAgendaIntactaAsync(card.Id, intervalo: 6, ease: 2.3, repeticiones: 2, proximoRepaso: Ahora.AddDays(6), ultimoResultado: "bien");
        Assert.Equal(0, await ContarLogsAsync(card.Id));
    }

    [Fact]
    public async Task Acertar_En_La_Practica_No_Alarga_El_Intervalo()
    {
        var card = await SembrarTarjetaConAgendaAsync(proximoRepaso: Ahora.AddDays(6), intervalo: 6, ease: 2.3, repeticiones: 2, ultimoResultado: "bien");
        var ronda = await SembrarRondaAsync(card.Id);

        await ServicioDeRondas().SaveAnswerAsync(ronda.Id, new SaveAnswerDto(card.Id, "mi intento", Result: "Saque"));
        await ServicioDeRondas().CerrarAsync(ronda.Id);

        await AssertAgendaIntactaAsync(card.Id, intervalo: 6, ease: 2.3, repeticiones: 2, proximoRepaso: Ahora.AddDays(6), ultimoResultado: "bien");
        Assert.Equal(0, await ContarLogsAsync(card.Id));
    }

    [Fact]
    public async Task Practicar_El_Mismo_Tema_Dos_Veces_En_Un_Dia_No_Toca_La_Agenda()
    {
        var card = await SembrarTarjetaConAgendaAsync(proximoRepaso: Ahora.AddDays(6), intervalo: 6, ease: 2.3, repeticiones: 2, ultimoResultado: "bien");

        var ronda1 = await SembrarRondaAsync(card.Id);
        await ServicioDeRondas().SaveAnswerAsync(ronda1.Id, new SaveAnswerDto(card.Id, "primera", Result: "Falle"));
        await ServicioDeRondas().CerrarAsync(ronda1.Id);

        var ronda2 = await SembrarRondaAsync(card.Id);
        await ServicioDeRondas().SaveAnswerAsync(ronda2.Id, new SaveAnswerDto(card.Id, "segunda", Result: "Saque"));
        await ServicioDeRondas().CerrarAsync(ronda2.Id);

        await AssertAgendaIntactaAsync(card.Id, intervalo: 6, ease: 2.3, repeticiones: 2, proximoRepaso: Ahora.AddDays(6), ultimoResultado: "bien");
        Assert.Equal(0, await ContarLogsAsync(card.Id));
    }

    // ---------------- Infraestructura del test ----------------

    // Un servicio nuevo por llamada: cada operación simula una request independiente
    // sobre el mismo contexto (como en producción, donde el DbContext es por request).
    private RoundService ServicioDeRondas() => new(
        rondas: new RoundRepository(_contexto),
        study: new StudyRepository(_contexto),
        topics: new Repository<Topic>(_contexto),
        cards: new CardRepository(_contexto),
        unitOfWork: _contexto,
        crearValidator: new CreateRoundValidator(),
        guardarValidator: new SaveAnswerValidator());

    private async Task<Card> SembrarTarjetaConAgendaAsync(
        DateTime proximoRepaso, int intervalo, double ease, int repeticiones, string? ultimoResultado)
    {
        var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", CreatedAt = Ahora };
        var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Tema", CreatedAt = Ahora };
        var nota = new Note { Id = Guid.NewGuid(), TopicId = tema.Id, Title = "[TEST] Nota", Body = "[TEST] cuerpo", CreatedAt = Ahora };
        var card = new Card { Id = Guid.NewGuid(), NoteId = nota.Id, Question = "[TEST] q", Answer = "[TEST] a", CreatedAt = Ahora };
        _contexto.Subjects.Add(materia);
        _contexto.Topics.Add(tema);
        _contexto.Notes.Add(nota);
        _contexto.Cards.Add(card);
        _contexto.ReviewSchedules.Add(new ReviewSchedule
        {
            Id = Guid.NewGuid(),
            CardId = card.Id,
            Interval = intervalo,
            EaseFactor = ease,
            Repetitions = repeticiones,
            NextReview = proximoRepaso,
            LastResult = ultimoResultado,
        });
        await _contexto.SaveChangesAsync();
        return card;
    }

    private async Task<PracticeRound> SembrarRondaAsync(Guid cardId)
    {
        var ronda = new PracticeRound
        {
            Id = Guid.NewGuid(),
            Date = DateOnly.FromDateTime(Ahora),
            Mode = RoundMode.ByTopic,
            CreatedAt = Ahora,
        };
        ronda.Answers.Add(new RoundAnswer
        {
            Id = Guid.NewGuid(),
            PracticeRoundId = ronda.Id,
            CardId = cardId,
            Order = 0,
            CreatedAt = Ahora,
        });
        _contexto.PracticeRounds.Add(ronda);
        await _contexto.SaveChangesAsync();
        return ronda;
    }

    /// <summary>Relee la agenda desde un contexto NUEVO: así se lee lo persistido, no lo rastreado.</summary>
    private async Task AssertAgendaIntactaAsync(
        Guid cardId, int intervalo, double ease, int repeticiones, DateTime proximoRepaso, string? ultimoResultado)
    {
        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(_conexion).Options;
        using var fresco = new ChunkerDbContext(opciones);
        var agenda = await fresco.ReviewSchedules.AsNoTracking().FirstAsync(s => s.CardId == cardId);
        Assert.Equal(intervalo, agenda.Interval);
        Assert.Equal(ease, agenda.EaseFactor);
        Assert.Equal(repeticiones, agenda.Repetitions);
        Assert.Equal(proximoRepaso, agenda.NextReview);
        Assert.Equal(ultimoResultado, agenda.LastResult);
    }

    private async Task<int> ContarLogsAsync(Guid cardId)
    {
        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(_conexion).Options;
        using var fresco = new ChunkerDbContext(opciones);
        return await fresco.ReviewLogs.CountAsync(l => l.CardId == cardId);
    }
}
