using System.Net;
using System.Net.Http.Json;
using Chunker.Application.DTOs.Pomodoros;
using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chunker.Tests;

/// <summary>
/// Endpoints de pausar y reanudar un ciclo Pomodoro (tarea 3.3/3.4, design.md D3/D6).
/// Test de integración: recorre routing, [Authorize] (auth de prueba) y SQLite temporal.
/// Cubre pausar (EnCurso -> Pausado) y reanudar, incluido el límite de pausa (D3): si
/// al reanudar ya pasaron más de <see cref="PomodoroLimits.PauseLimitMinutes"/> minutos
/// desde PausedAt, la sesión NO vuelve a EnCurso sino que pasa a PendienteDeCierre.
/// </summary>
public class PomodoroPauseResumeEndpointTests : IClassFixture<ChunkerWebApplicationFactory>
{
    private readonly ChunkerWebApplicationFactory _factory;

    public PomodoroPauseResumeEndpointTests(ChunkerWebApplicationFactory factory) => _factory = factory;

    private async Task<Guid> SeedSessionAsync(PomodoroStatus status, DateTime? pausedAt = null)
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
                PausedAt = pausedAt
            };
            db.Subjects.Add(materia);
            db.Topics.Add(tema);
            db.PomodoroSessions.Add(sesion);
            return Task.CompletedTask;
        });
        return sessionId;
    }

    [Fact]
    public async Task Pausar_Sesion_EnCurso_Queda_Pausada_Con_PausedAt()
    {
        var id = await SeedSessionAsync(PomodoroStatus.InProgress);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/pause", null);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var dto = await resp.Content.ReadFromJsonAsync<PomodoroSessionDto>();
        Assert.NotNull(dto);
        Assert.Equal("Pausado", dto!.Status);
        Assert.NotNull(dto.PausedAt);
    }

    [Fact]
    public async Task Pausar_Sesion_Inexistente_Devuelve_404()
    {
        var cliente = _factory.CreateClient();
        var resp = await cliente.PostAsync($"/api/pomodoros/{Guid.NewGuid()}/pause", null);
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Pausar_Sesion_Ya_Pausada_Devuelve_409()
    {
        var id = await SeedSessionAsync(PomodoroStatus.Paused, pausedAt: DateTime.UtcNow);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/pause", null);
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Reanudar_Dentro_Del_Limite_Vuelve_A_EnCurso_Sin_PausedAt()
    {
        // Pausada hace 2 minutos: muy por debajo del límite (10 min).
        var id = await SeedSessionAsync(PomodoroStatus.Paused, pausedAt: DateTime.UtcNow.AddMinutes(-2));
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/resume", null);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var dto = await resp.Content.ReadFromJsonAsync<PomodoroSessionDto>();
        Assert.NotNull(dto);
        Assert.Equal("EnCurso", dto!.Status);
        Assert.Null(dto.PausedAt);
        // El tiempo de pausa no se cuenta como foco: este endpoint no toca
        // ActualFocusSec (esa responsabilidad es del frontend al completar).
        Assert.Null(dto.ActualFocusSec);
    }

    [Fact]
    public async Task Reanudar_Superado_El_Limite_Pasa_A_PendienteDeCierre()
    {
        // Pausada hace 15 minutos: supera el límite de 10 (PomodoroLimits.PauseLimitMinutes).
        var id = await SeedSessionAsync(PomodoroStatus.Paused, pausedAt: DateTime.UtcNow.AddMinutes(-15));
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/resume", null);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var dto = await resp.Content.ReadFromJsonAsync<PomodoroSessionDto>();
        Assert.NotNull(dto);
        Assert.Equal("PendienteDeCierre", dto!.Status);
    }

    [Fact]
    public async Task Reanudar_Sesion_Que_No_Esta_Pausada_Devuelve_409()
    {
        var id = await SeedSessionAsync(PomodoroStatus.InProgress);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/resume", null);
        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Reanudar_Sesion_Inexistente_Devuelve_404()
    {
        var cliente = _factory.CreateClient();
        var resp = await cliente.PostAsync($"/api/pomodoros/{Guid.NewGuid()}/resume", null);
        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }
}
