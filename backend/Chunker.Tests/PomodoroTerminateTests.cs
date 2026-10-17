using System.Net;
using System.Net.Http.Json;
using Chunker.Application.DTOs.Pomodoros;
using Chunker.Application.Interfaces;
using Chunker.Application.Services;
using Chunker.Application.Validators;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Chunker.Tests.Fakes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chunker.Tests;

/// <summary>
/// Terminar por emergencia (tarea 3.5/3.6, design.md D4/D6) y evaluación del
/// límite de pausa AL CONSULTAR (design.md D3: "se evalúa AL VOLVER", no solo
/// cuando el usuario pulsa reanudar). Terminar es la salida de emergencia: deja
/// el bloque PendienteDeCierre SIN perder el foco ya hecho (no toca
/// ActualFocusSec, igual que pause/resume). Es distinta de Cancelar (destructiva,
/// D4) y de pausar (suave/reanudable).
/// </summary>
public class PomodoroTerminateTests : IClassFixture<ChunkerWebApplicationFactory>
{
    private readonly ChunkerWebApplicationFactory _factory;

    public PomodoroTerminateTests(ChunkerWebApplicationFactory factory) => _factory = factory;

    private async Task<Guid> SeedSessionAsync(PomodoroStatus status, DateTime? pausedAt = null, int? actualFocusSec = null)
    {
        var sessionId = Guid.NewGuid();
        await _factory.SeedAsync(db =>
        {
            var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", CreatedAt = DateTime.UtcNow };
            var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Tema", CreatedAt = DateTime.UtcNow };
            var sesion = new PomodoroSession
            {
                Id = sessionId,
                SubjectId = materia.Id,
                TopicId = tema.Id,
                FocusPhaseMin = 25,
                NotesPhaseMin = 5,
                OffScreenPhaseMin = 3,
                StartedAt = DateTime.UtcNow,
                Status = status,
                PausedAt = pausedAt,
                ActualFocusSec = actualFocusSec
            };
            db.Subjects.Add(materia);
            db.Topics.Add(tema);
            db.PomodoroSessions.Add(sesion);
            return Task.CompletedTask;
        });
        return sessionId;
    }

    [Fact]
    public async Task Terminar_Sesion_EnCurso_Pasa_A_PendienteDeCierre_Sin_Tocar_El_Foco()
    {
        var id = await SeedSessionAsync(PomodoroStatus.InProgress, actualFocusSec: 123);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/terminate", null);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var dto = await resp.Content.ReadFromJsonAsync<PomodoroSessionDto>();
        Assert.NotNull(dto);
        Assert.Equal("PendienteDeCierre", dto!.Status);
        // El tiempo de foco ya hecho NO se pierde: terminate no lo toca.
        Assert.Equal(123, dto.ActualFocusSec);
    }

    [Fact]
    public async Task Terminar_Sesion_Pausada_Tambien_Pasa_A_PendienteDeCierre()
    {
        // Terminar es una salida válida en cualquier estado "vivo" del ciclo,
        // no solo EnCurso: pausada también puede terminarse por emergencia.
        var id = await SeedSessionAsync(PomodoroStatus.Paused, pausedAt: DateTime.UtcNow.AddMinutes(-2));
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/terminate", null);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var dto = await resp.Content.ReadFromJsonAsync<PomodoroSessionDto>();
        Assert.NotNull(dto);
        Assert.Equal("PendienteDeCierre", dto!.Status);
    }

    [Fact]
    public async Task Terminar_Sesion_Inexistente_Devuelve_404()
    {
        var cliente = _factory.CreateClient();
        var resp = await cliente.PostAsync($"/api/pomodoros/{Guid.NewGuid()}/terminate", null);
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Terminar_Sesion_Ya_PendienteDeCierre_Devuelve_409()
    {
        var id = await SeedSessionAsync(PomodoroStatus.PendingClosure);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/terminate", null);
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Theory]
    [InlineData(PomodoroStatus.Complete)]
    [InlineData(PomodoroStatus.Incomplete)]
    [InlineData(PomodoroStatus.Cancelled)]
    public async Task Terminar_Sesion_En_Estado_Terminal_Devuelve_409(PomodoroStatus estadoTerminal)
    {
        var id = await SeedSessionAsync(estadoTerminal);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/terminate", null);
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    // ---------- Evaluación del límite de pausa AL CONSULTAR (design.md D3) ----------

    /// <summary>Bitácora falsa para construir el servicio directamente (misma técnica que PomodoroStatusTests).</summary>
    private class FakeJournalRepository : IJournalRepository
    {
        public Task<List<JournalEntryDto>> ListBySubjectAsync(Guid subjectId, CancellationToken ct = default)
            => Task.FromResult(new List<JournalEntryDto>());
    }

    [Fact]
    public async Task EvaluatePauseLimitAsync_Marca_PendienteDeCierre_Sin_Pasar_Por_Resume()
    {
        // D3: "el límite se evalúa AL VOLVER" — es decir, al CONSULTAR la sesión,
        // no solo cuando el usuario pulsa "reanudar". Este test prueba el
        // mecanismo directamente contra el servicio, sin invocar ResumeAsync,
        // para que GET /pomodoros/pendiente (tarea 3.7/3.8) pueda reusarlo igual.
        var subjects = new FakeRepository<Subject>();
        var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = DateTime.UtcNow };
        await subjects.AddAsync(materia);

        var topics = new FakeRepository<Topic>();
        var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Tema", CreatedAt = DateTime.UtcNow };
        await topics.AddAsync(tema);

        var sessions = new FakeRepository<PomodoroSession>();
        var sesion = new PomodoroSession
        {
            Id = Guid.NewGuid(),
            SubjectId = materia.Id,
            TopicId = tema.Id,
            StartedAt = DateTime.UtcNow,
            Status = PomodoroStatus.Paused,
            // Pausada hace 15 minutos: supera el límite (10 min) sin que nadie
            // haya tocado "reanudar".
            PausedAt = DateTime.UtcNow.AddMinutes(-15)
        };
        await sessions.AddAsync(sesion);

        var servicio = new PomodoroService(
            sessions: sessions,
            subjects: subjects,
            topics: topics,
            distractions: new FakeRepository<Distraction>(),
            journal: new FakeJournalRepository(),
            unitOfWork: new FakeUnitOfWork(),
            startValidator: new StartPomodoroValidator(),
            completeValidator: new CompletePomodoroValidator(),
            distractionValidator: new CreateDistractionValidator());

        var dto = await servicio.EvaluatePauseLimitAsync(sesion.Id);

        Assert.Equal("PendienteDeCierre", dto.Status);
        Assert.Equal(PomodoroStatus.PendingClosure, sessions.Items.Single().Status);
    }
}
