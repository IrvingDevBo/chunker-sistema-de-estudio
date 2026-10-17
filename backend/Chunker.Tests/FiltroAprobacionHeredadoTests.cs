using Chunker.Application.DTOs.Google;
using Chunker.Application.Interfaces;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Infrastructure.Persistence.Repositories;
using Chunker.Tests.Fakes;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Chunker.Tests;

/// <summary>
/// Tarea 4.5: SuggestionService (alimenta el puente) y CalendarSynchronizer
/// (empuja a Google Calendar) HEREDAN el filtro de aprobación sin modificarse,
/// porque consumen las consultas del repositorio donde vive el filtro (D3).
///
/// Por eso ambos servicios se construyen con el CardRepository REAL sobre SQLite:
/// una tarjeta en práctica y vencida no debe producir ni sugerencia ni evento.
/// </summary>
public class FiltroAprobacionHeredadoTests : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly ChunkerDbContext _contexto;
    private readonly CardRepository _cards;
    private Guid _temaAprobadoId;
    private Guid _cardAprobadaId;
    private Guid _cardEnPracticaId;

    public FiltroAprobacionHeredadoTests()
    {
        _conexion = new SqliteConnection("Data Source=:memory:");
        _conexion.Open();
        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(_conexion).Options;
        _contexto = new ChunkerDbContext(opciones);
        _contexto.Database.EnsureCreated();
        _cards = new CardRepository(_contexto);
    }

    public void Dispose()
    {
        _contexto.Dispose();
        _conexion.Dispose();
    }

    [Fact]
    public async Task SuggestionService_No_Sugiere_Repaso_De_Tarjetas_En_Practica()
    {
        await SembrarDosTemasAsync();

        var servicio = new SuggestionService(
            _cards,
            new FakeStudyRepositoryParaSugerencias(),
            new FakeStudyServiceParaSugerencias(),
            new FakeBridgeRepositoryParaSugerencias(),
            new FakeReviewSpeedServiceParaSugerencias());

        var resultado = await servicio.GetAsync(DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1));

        var repasos = resultado.Items.Where(i => i.Type == "repaso").ToList();
        Assert.Single(repasos);
        Assert.Equal(_temaAprobadoId, repasos[0].TopicId);
    }

    [Fact]
    public async Task CalendarSynchronizer_No_Crea_Evento_De_Tarjetas_En_Practica()
    {
        await SembrarDosTemasAsync();

        var calendario = new FakeCalendarProvider();
        var sync = new CalendarSynchronizer(
            _cards, new Repository<CalendarEvent>(_contexto), calendario, _contexto);

        var resumen = await sync.SyncAsync(DateTime.UtcNow);

        Assert.Equal(1, resumen.Created);
        Assert.Contains(_cardAprobadaId, calendario.Creados);
        Assert.DoesNotContain(_cardEnPracticaId, calendario.Creados);
    }

    // ---------- Siembra: un tema aprobado y uno en práctica, ambos vencidos ----------

    private async Task SembrarDosTemasAsync()
    {
        var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = DateTime.UtcNow };
        var temaAprobado = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Tema aprobado", CreatedAt = DateTime.UtcNow };
        var temaPractica = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Tema en práctica", CreatedAt = DateTime.UtcNow };
        _temaAprobadoId = temaAprobado.Id;
        _contexto.AddRange(materia, temaAprobado, temaPractica);
        await _contexto.SaveChangesAsync();

        _cardAprobadaId = await SembrarTarjetaAsync(temaAprobado.Id, approvedAt: DateTime.UtcNow.AddDays(-30));
        _cardEnPracticaId = await SembrarTarjetaAsync(temaPractica.Id, approvedAt: null);
    }

    private async Task<Guid> SembrarTarjetaAsync(Guid temaId, DateTime? approvedAt)
    {
        var nota = new Note { Id = Guid.NewGuid(), TopicId = temaId, Title = "[TEST] Nota", Body = "x", CreatedAt = DateTime.UtcNow };
        var card = new Card { Id = Guid.NewGuid(), NoteId = nota.Id, Question = "[TEST] q", Answer = "[TEST] a", CreatedAt = DateTime.UtcNow, ApprovedAt = approvedAt };
        _contexto.Notes.Add(nota);
        _contexto.Cards.Add(card);
        _contexto.ReviewSchedules.Add(new ReviewSchedule { Id = Guid.NewGuid(), CardId = card.Id, NextReview = DateTime.UtcNow.AddDays(-1) });
        await _contexto.SaveChangesAsync();
        return card.Id;
    }

    /// <summary>Doble de prueba del puerto de calendario: registra qué tarjetas se crearon.</summary>
    private sealed class FakeCalendarProvider : ICalendarProvider
    {
        public List<Guid> Creados { get; } = new();

        public Task<string> EnsureCalendarAsync(CancellationToken ct = default) => Task.FromResult("cal-test");

        public Task<string> CreateEventAsync(string calendarId, string titulo, DateOnly fecha, Guid cardId, CancellationToken ct = default)
        {
            Creados.Add(cardId);
            return Task.FromResult(Guid.NewGuid().ToString());
        }

        public Task UpdateDateAsync(string calendarId, string eventId, DateOnly fecha, CancellationToken ct = default) => Task.CompletedTask;
        public Task DeleteEventAsync(string calendarId, string eventId, CancellationToken ct = default) => Task.CompletedTask;
    }
}
