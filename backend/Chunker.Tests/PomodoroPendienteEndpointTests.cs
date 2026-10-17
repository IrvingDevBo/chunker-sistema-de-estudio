using System.Net;
using System.Net.Http.Json;
using Chunker.Application.DTOs.Pomodoros;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chunker.Tests;

/// <summary>
/// Resolución del pendiente de cierre y bloqueo de inicio (tarea 3.7/3.8,
/// design.md D5/D6). Cubre: `GET /pomodoros/pendiente` (devuelve el ciclo
/// activo, re-evaluando el límite de pausa al consultar), `POST
/// /{id}/close-without-note` (cierra sin nota -> Incompleto) y que `POST
/// /{id}/complete` ahora también resuelve un PendienteDeCierre (no solo
/// EnCurso). También cubre el bloqueo: no se puede iniciar otro pomodoro
/// mientras exista uno PendienteDeCierre sin resolver.
/// </summary>
public class PomodoroPendienteEndpointTests : IClassFixture<ChunkerWebApplicationFactory>
{
    private readonly ChunkerWebApplicationFactory _factory;

    public PomodoroPendienteEndpointTests(ChunkerWebApplicationFactory factory) => _factory = factory;

    private async Task<(Guid sessionId, Guid subjectId, Guid topicId)> SeedSessionAsync(
        PomodoroStatus status, DateTime? pausedAt = null)
    {
        var sessionId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();
        var topicId = Guid.NewGuid();
        await _factory.SeedAsync(db =>
        {
            var materia = new Subject { Id = subjectId, Name = "[TEST] Materia", CreatedAt = DateTime.UtcNow };
            var tema = new Topic { Id = topicId, SubjectId = subjectId, Name = "[TEST] Tema", CreatedAt = DateTime.UtcNow };
            var sesion = new PomodoroSession
            {
                Id = sessionId,
                SubjectId = subjectId,
                TopicId = topicId,
                FocusPhaseMin = 25,
                NotesPhaseMin = 5,
                OffScreenPhaseMin = 3,
                StartedAt = DateTime.UtcNow,
                Status = status,
                PausedAt = pausedAt
            };
            db.Subjects.Add(materia);
            db.Topics.Add(tema);
            db.PomodoroSessions.Add(sesion);
            return Task.CompletedTask;
        });
        return (sessionId, subjectId, topicId);
    }

    /// <summary>Limpia cualquier sesión [TEST] previa para que GET /pendiente vea un estado limpio.</summary>
    private async Task LimpiarSesionesAsync()
    {
        await _factory.SeedAsync(async db =>
        {
            var sesiones = await db.PomodoroSessions.ToListAsync();
            db.PomodoroSessions.RemoveRange(sesiones);
        });
    }

    [Fact]
    public async Task Pendiente_Sin_Ninguna_Sesion_Activa_Devuelve_204()
    {
        await LimpiarSesionesAsync();
        var cliente = _factory.CreateClient();

        var resp = await cliente.GetAsync("/api/pomodoros/pendiente");

        Assert.Equal(HttpStatusCode.NoContent, resp.StatusCode);
    }

    [Fact]
    public async Task Pendiente_Con_Sesion_PendienteDeCierre_La_Devuelve()
    {
        await LimpiarSesionesAsync();
        var (id, _, _) = await SeedSessionAsync(PomodoroStatus.PendingClosure);
        var cliente = _factory.CreateClient();

        var resp = await cliente.GetAsync("/api/pomodoros/pendiente");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var dto = await resp.Content.ReadFromJsonAsync<PomodoroSessionDto>();
        Assert.NotNull(dto);
        Assert.Equal(id, dto!.Id);
        Assert.Equal("PendienteDeCierre", dto.Status);
    }

    [Fact]
    public async Task Pendiente_Con_Pausa_Vencida_La_Devuelve_Ya_Como_PendienteDeCierre()
    {
        await LimpiarSesionesAsync();
        // Pausada hace 15 minutos: supera el límite (10 min). GET /pendiente
        // debe re-evaluar el límite al consultar (D3/D5), no devolver "Pausado"
        // desactualizado.
        await SeedSessionAsync(PomodoroStatus.Paused, pausedAt: DateTime.UtcNow.AddMinutes(-15));
        var cliente = _factory.CreateClient();

        var resp = await cliente.GetAsync("/api/pomodoros/pendiente");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var dto = await resp.Content.ReadFromJsonAsync<PomodoroSessionDto>();
        Assert.NotNull(dto);
        Assert.Equal("PendienteDeCierre", dto!.Status);
    }

    [Fact]
    public async Task Resolver_Con_Nota_Sobre_PendienteDeCierre_Lo_Deja_Completo()
    {
        var (id, _, _) = await SeedSessionAsync(PomodoroStatus.PendingClosure);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsJsonAsync($"/api/pomodoros/{id}/complete", new { });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var dto = await resp.Content.ReadFromJsonAsync<PomodoroSessionDto>();
        Assert.NotNull(dto);
        Assert.Equal("Completo", dto!.Status);
    }

    [Fact]
    public async Task Resolver_Sin_Nota_Sobre_PendienteDeCierre_Lo_Deja_Incompleto_Con_CompletedAt()
    {
        var (id, _, _) = await SeedSessionAsync(PomodoroStatus.PendingClosure);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/close-without-note", null);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var dto = await resp.Content.ReadFromJsonAsync<PomodoroSessionDto>();
        Assert.NotNull(dto);
        Assert.Equal("Incompleto", dto!.Status);
        Assert.NotNull(dto.CompletedAt);
    }

    [Theory]
    [InlineData(PomodoroStatus.InProgress)]
    [InlineData(PomodoroStatus.Paused)]
    [InlineData(PomodoroStatus.Complete)]
    [InlineData(PomodoroStatus.Incomplete)]
    [InlineData(PomodoroStatus.Cancelled)]
    public async Task CloseWithoutNote_Sobre_Sesion_No_PendienteDeCierre_Devuelve_409(PomodoroStatus estado)
    {
        var (id, _, _) = await SeedSessionAsync(estado);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/close-without-note", null);
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task CloseWithoutNote_Sobre_Sesion_Inexistente_Devuelve_404()
    {
        var cliente = _factory.CreateClient();
        var resp = await cliente.PostAsync($"/api/pomodoros/{Guid.NewGuid()}/close-without-note", null);
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Iniciar_Pomodoro_Con_Pendiente_Sin_Resolver_Devuelve_409()
    {
        await LimpiarSesionesAsync();
        var (_, subjectId, topicId) = await SeedSessionAsync(PomodoroStatus.PendingClosure);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsJsonAsync("/api/pomodoros", new
        {
            SubjectId = subjectId,
            TopicId = topicId,
            FocusPhaseMin = 25,
            NotesPhaseMin = 5,
            OffScreenPhaseMin = 3
        });

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Iniciar_Pomodoro_Sin_Pendiente_Funciona_Normalmente()
    {
        await LimpiarSesionesAsync();
        var subjectId = Guid.NewGuid();
        var topicId = Guid.NewGuid();
        await _factory.SeedAsync(db =>
        {
            var materia = new Subject { Id = subjectId, Name = "[TEST] Materia", CreatedAt = DateTime.UtcNow };
            var tema = new Topic { Id = topicId, SubjectId = subjectId, Name = "[TEST] Tema", CreatedAt = DateTime.UtcNow };
            db.Subjects.Add(materia);
            db.Topics.Add(tema);
            return Task.CompletedTask;
        });
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsJsonAsync("/api/pomodoros", new
        {
            SubjectId = subjectId,
            TopicId = topicId,
            FocusPhaseMin = 25,
            NotesPhaseMin = 5,
            OffScreenPhaseMin = 3
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task Iniciar_Pomodoro_Con_Sesion_EnCurso_No_Se_Bloquea_Por_Esta_Regla()
    {
        // El bloqueo nuevo es específicamente contra PendienteDeCierre; una
        // sesión EnCurso no es "pendiente de cierre" y no activa esta regla.
        await LimpiarSesionesAsync();
        var (_, subjectId, topicId) = await SeedSessionAsync(PomodoroStatus.InProgress);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsJsonAsync("/api/pomodoros", new
        {
            SubjectId = subjectId,
            TopicId = topicId,
            FocusPhaseMin = 25,
            NotesPhaseMin = 5,
            OffScreenPhaseMin = 3
        });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }
}
