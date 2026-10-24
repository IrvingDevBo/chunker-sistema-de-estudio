using System.Net;
using System.Net.Http.Json;
using Chunker.Application.DTOs.Pomodoros;
using Chunker.Domain.Entities;

namespace Chunker.Tests;

/// <summary>
/// Spec pomodoro (G4, design D3): cancelar el foco cierra el ciclo EN EL SERVIDOR.
/// `POST /api/pomodoros/{id}/cancel` pasa a Cancelado desde EnCurso o Pausado; desde
/// cualquier otro estado responde 409. Una sesión cancelada no vuelve a aparecer como
/// pendiente.
/// </summary>
public class PomodoroCancelEndpointTests : IClassFixture<ChunkerWebApplicationFactory>
{
    private readonly ChunkerWebApplicationFactory _factory;

    public PomodoroCancelEndpointTests(ChunkerWebApplicationFactory factory) => _factory = factory;

    private async Task<Guid> SeedSessionAsync(PomodoroStatus status, DateTime? pausedAt = null)
    {
        var sessionId = Guid.NewGuid();
        await _factory.SeedAsync(db =>
        {
            var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", CreatedAt = DateTime.UtcNow };
            var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Tema", CreatedAt = DateTime.UtcNow };
            db.Subjects.Add(materia);
            db.Topics.Add(tema);
            db.PomodoroSessions.Add(new PomodoroSession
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
            });
            return Task.CompletedTask;
        });
        return sessionId;
    }

    [Fact]
    public async Task Cancelar_Sesion_EnCurso_La_Deja_Cancelada()
    {
        var id = await SeedSessionAsync(PomodoroStatus.InProgress);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var dto = await resp.Content.ReadFromJsonAsync<PomodoroSessionDto>();
        Assert.NotNull(dto);
        Assert.Equal("Cancelado", dto!.Status);
    }

    [Fact]
    public async Task Cancelar_Sesion_Pausada_La_Deja_Cancelada()
    {
        var id = await SeedSessionAsync(PomodoroStatus.Paused, pausedAt: DateTime.UtcNow.AddMinutes(-1));
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var dto = await resp.Content.ReadFromJsonAsync<PomodoroSessionDto>();
        Assert.Equal("Cancelado", dto!.Status);
    }

    [Theory]
    [InlineData(PomodoroStatus.Complete)]
    [InlineData(PomodoroStatus.Incomplete)]
    [InlineData(PomodoroStatus.Cancelled)]
    public async Task Cancelar_Sesion_Ya_Cerrada_Devuelve_409(PomodoroStatus estado)
    {
        var id = await SeedSessionAsync(estado);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/cancel", null);

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    [Fact]
    public async Task Cancelar_Sesion_Inexistente_Devuelve_404()
    {
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{Guid.NewGuid()}/cancel", null);

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task Sesion_Cancelada_No_Vuelve_Como_Pendiente()
    {
        var id = await SeedSessionAsync(PomodoroStatus.InProgress);
        var cliente = _factory.CreateClient();
        await cliente.PostAsync($"/api/pomodoros/{id}/cancel", null);

        var resp = await cliente.GetAsync("/api/pomodoros/pendiente");

        // Puede no haber ningún pendiente (204) o haber otro de otro test; en ningún caso es esta sesión.
        if (resp.StatusCode == HttpStatusCode.OK)
        {
            var pendiente = await resp.Content.ReadFromJsonAsync<PomodoroSessionDto>();
            Assert.NotEqual(id, pendiente!.Id);
        }
        else
        {
            Assert.Equal(HttpStatusCode.NoContent, resp.StatusCode);
        }
    }
}
