using System.Net;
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
/// Pasada INDEPENDIENTE del `tester` (modo B) sobre el change
/// confirmacion-feedback-y-pausa-pomodoro: refuerza con casos borde de
/// transición de estado que los archivos existentes (PomodoroPauseResumeEndpointTests,
/// PomodoroTerminateTests, PomodoroPendienteEndpointTests) no cubrían:
///   1. Pausar/reanudar sobre CUALQUIER estado inválido (no solo el más obvio)
///      devuelve 409, nunca 200 ni 500.
///   2. El bloqueo de "no iniciar con un pendiente sin resolver" (StartAsync)
///      también aplica cuando el pendiente es de OTRA materia/tema — la regla
///      es "cualquier pendiente", no "un pendiente de la misma materia".
/// </summary>
public class PomodoroStatusTransitionEdgeTests : IClassFixture<ChunkerWebApplicationFactory>
{
    private readonly ChunkerWebApplicationFactory _factory;

    public PomodoroStatusTransitionEdgeTests(ChunkerWebApplicationFactory factory) => _factory = factory;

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

    // ---------- Pausar sobre cualquier estado que no sea EnCurso: 409 ----------

    [Theory]
    [InlineData(PomodoroStatus.PendingClosure)]
    [InlineData(PomodoroStatus.Complete)]
    [InlineData(PomodoroStatus.Incomplete)]
    [InlineData(PomodoroStatus.Cancelled)]
    public async Task Pausar_Sobre_Estado_Invalido_Devuelve_409_Nunca_200_Ni_500(PomodoroStatus estado)
    {
        // PomodoroPauseResumeEndpointTests ya cubre "pausar una ya pausada"; esta
        // completa la matriz con los estados que esa prueba no tocaba:
        // PendienteDeCierre y los tres terminales.
        var id = await SeedSessionAsync(estado);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/pause", null);

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    // ---------- Reanudar sobre cualquier estado que no sea Pausado: 409 ----------

    [Theory]
    [InlineData(PomodoroStatus.PendingClosure)]
    [InlineData(PomodoroStatus.Complete)]
    [InlineData(PomodoroStatus.Incomplete)]
    [InlineData(PomodoroStatus.Cancelled)]
    public async Task Reanudar_Sobre_Estado_Invalido_Devuelve_409_Nunca_200_Ni_500(PomodoroStatus estado)
    {
        // PomodoroPauseResumeEndpointTests ya cubre "reanudar una EnCurso"; esta
        // completa la matriz con PendienteDeCierre y los tres terminales.
        var id = await SeedSessionAsync(estado);
        var cliente = _factory.CreateClient();

        var resp = await cliente.PostAsync($"/api/pomodoros/{id}/resume", null);

        Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
    }

    // ---------- StartAsync: el bloqueo es "cualquier pendiente", no "de la misma materia" ----------

    [Fact]
    public async Task Iniciar_Pomodoro_Con_Pendiente_De_OTRA_Materia_Tambien_Se_Bloquea()
    {
        // PomodoroPendienteEndpointTests.Iniciar_Pomodoro_Con_Pendiente_Sin_Resolver_Devuelve_409
        // siembra el pendiente y arranca el nuevo pomodoro con LA MISMA
        // materia/tema. Este test prueba la lectura literal de la regla
        // (design.md D5/D6: "cualquier pendiente", sin importar de qué
        // materia): un pendiente de la materia A debe bloquear igual el
        // intento de empezar en la materia B.
        var subjects = new FakeRepository<Subject>();
        var materiaPendiente = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia pendiente", Type = SubjectType.Study, CreatedAt = DateTime.UtcNow };
        var materiaNueva = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia nueva", Type = SubjectType.Study, CreatedAt = DateTime.UtcNow };
        await subjects.AddAsync(materiaPendiente);
        await subjects.AddAsync(materiaNueva);

        var topics = new FakeRepository<Topic>();
        var temaPendiente = new Topic { Id = Guid.NewGuid(), SubjectId = materiaPendiente.Id, Name = "[TEST] Tema pendiente", CreatedAt = DateTime.UtcNow };
        var temaNuevo = new Topic { Id = Guid.NewGuid(), SubjectId = materiaNueva.Id, Name = "[TEST] Tema nuevo", CreatedAt = DateTime.UtcNow };
        await topics.AddAsync(temaPendiente);
        await topics.AddAsync(temaNuevo);

        var sessions = new FakeRepository<PomodoroSession>();
        await sessions.AddAsync(new PomodoroSession
        {
            Id = Guid.NewGuid(),
            SubjectId = materiaPendiente.Id,
            TopicId = temaPendiente.Id,
            StartedAt = DateTime.UtcNow,
            Status = PomodoroStatus.PendingClosure
        });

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

        // Empieza en la materia NUEVA, sin relación con la pendiente.
        var ex = await Assert.ThrowsAsync<Chunker.Application.Common.Exceptions.ConflictException>(
            () => servicio.StartAsync(new StartPomodoroDto(materiaNueva.Id, temaNuevo.Id)));

        Assert.Contains("pendiente", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    // ---------- AddDistractionAsync: ¿el guard de CompletedAt deja un hueco? ----------

    /// <summary>
    /// SOSPECHA señalada en el encargo del tester: `AddDistractionAsync` usa
    /// `session.CompletedAt is not null` como guarda (ver PomodoroService.cs,
    /// línea ~346), pero una sesión Pausada o PendienteDeCierre TODAVÍA tiene
    /// `CompletedAt == null` (ese campo solo se sella al completar/cerrar). Si
    /// es un hueco real, este test debe dar ROJO contra el código actual: una
    /// sesión pausada no debería poder seguir sumando distracciones (el
    /// usuario no está "en foco", está fuera del ciclo activo). NO se arregla
    /// aquí — solo se documenta con el test.
    /// </summary>
    [Fact]
    public async Task AddDistraction_Sobre_Sesion_PAUSADA_Deberia_Rechazarse_Pero_El_Guard_Actual_Solo_Mira_CompletedAt()
    {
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
            PausedAt = DateTime.UtcNow,
            CompletedAt = null, // <- todavía null: así queda una sesión pausada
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

        // EXPECTATIVA correcta: una sesión que no está EnCurso (acá, Pausada) no
        // debería admitir una distracción nueva -> debería lanzar ConflictException.
        await Assert.ThrowsAsync<Chunker.Application.Common.Exceptions.ConflictException>(
            () => servicio.AddDistractionAsync(sesion.Id, new CreateDistractionDto("pensamiento intruso")));
    }

    /// <summary>Mismo hueco, para PendienteDeCierre (también CompletedAt == null hasta cerrar).</summary>
    [Fact]
    public async Task AddDistraction_Sobre_Sesion_PendienteDeCierre_Deberia_Rechazarse_Pero_El_Guard_Actual_Solo_Mira_CompletedAt()
    {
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
            Status = PomodoroStatus.PendingClosure,
            CompletedAt = null,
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

        await Assert.ThrowsAsync<Chunker.Application.Common.Exceptions.ConflictException>(
            () => servicio.AddDistractionAsync(sesion.Id, new CreateDistractionDto("pensamiento intruso")));
    }
}
