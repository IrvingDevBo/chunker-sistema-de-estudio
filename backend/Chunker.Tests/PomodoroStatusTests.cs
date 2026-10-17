using Chunker.Application.DTOs.Pomodoros;
using Chunker.Application.Interfaces;
using Chunker.Application.Services;
using Chunker.Application.Validators;
using Chunker.Domain.Entities;
using Chunker.Tests.Fakes;

namespace Chunker.Tests;

/// <summary>Bitácora falsa: PomodoroService la inyecta pero StartAsync no la toca.</summary>
public class FakeJournalRepository : IJournalRepository
{
    public Task<List<JournalEntryDto>> ListBySubjectAsync(Guid subjectId, CancellationToken ct = default)
        => Task.FromResult(new List<JournalEntryDto>());
}

/// <summary>
/// Tarea 3.1/3.2 (design.md D1): el estado de una sesión Pomodoro deja de
/// inferirse de <c>CompletedAt</c> y pasa a vivir en un campo explícito
/// <c>PomodoroStatus</c>. Cubre: (a) que el enum tiene los 6 valores esperados,
/// (b) que el mapeo español↔inglés (misma técnica que SessionMode/RoundMode)
/// es correcto en ambos sentidos, y (c) que una sesión recién iniciada nace
/// en <c>InProgress</c> (EnCurso) — no en un estado inferido.
/// </summary>
public class PomodoroStatusTests
{
    // ---------- (a) El enum tiene los 6 valores esperados ----------

    [Fact]
    public void PomodoroStatus_Tiene_Los_Seis_Valores_Esperados()
    {
        var valores = Enum.GetValues<PomodoroStatus>();

        Assert.Equal(6, valores.Length);
        Assert.Contains(PomodoroStatus.InProgress, valores);
        Assert.Contains(PomodoroStatus.Paused, valores);
        Assert.Contains(PomodoroStatus.PendingClosure, valores);
        Assert.Contains(PomodoroStatus.Complete, valores);
        Assert.Contains(PomodoroStatus.Incomplete, valores);
        Assert.Contains(PomodoroStatus.Cancelled, valores);
    }

    // ---------- (b) Mapeo de persistencia español↔inglés, ida y vuelta ----------

    [Theory]
    [InlineData(PomodoroStatus.InProgress, "EnCurso")]
    [InlineData(PomodoroStatus.Paused, "Pausado")]
    [InlineData(PomodoroStatus.PendingClosure, "PendienteDeCierre")]
    [InlineData(PomodoroStatus.Complete, "Completo")]
    [InlineData(PomodoroStatus.Incomplete, "Incompleto")]
    [InlineData(PomodoroStatus.Cancelled, "Cancelado")]
    public void ToDb_Serializa_Al_Texto_Espanol_Esperado(PomodoroStatus valor, string esperado)
    {
        Assert.Equal(esperado, valor.ToDb());
    }

    [Theory]
    [InlineData("EnCurso", PomodoroStatus.InProgress)]
    [InlineData("Pausado", PomodoroStatus.Paused)]
    [InlineData("PendienteDeCierre", PomodoroStatus.PendingClosure)]
    [InlineData("Completo", PomodoroStatus.Complete)]
    [InlineData("Incompleto", PomodoroStatus.Incomplete)]
    [InlineData("Cancelado", PomodoroStatus.Cancelled)]
    public void TryParsePomodoroStatus_Reconstruye_El_Valor_De_C_Sharp(string texto, PomodoroStatus esperado)
    {
        var ok = EnumPersistence.TryParsePomodoroStatus(texto, false, out var valor);

        Assert.True(ok);
        Assert.Equal(esperado, valor);
    }

    // ---------- (c) Una sesión nueva nace EnCurso ----------

    private static PomodoroService ServicioDePomodoro(
        FakeRepository<PomodoroSession> sessions, FakeRepository<Subject> subjects, FakeRepository<Topic> topics) => new(
            sessions: sessions,
            subjects: subjects,
            topics: topics,
            distractions: new FakeRepository<Distraction>(),
            journal: new FakeJournalRepository(),
            unitOfWork: new FakeUnitOfWork(),
            startValidator: new StartPomodoroValidator(),
            completeValidator: new CompletePomodoroValidator(),
            distractionValidator: new CreateDistractionValidator());

    [Fact]
    public async Task StartAsync_La_Sesion_Nace_En_Estado_InProgress()
    {
        var subjects = new FakeRepository<Subject>();
        var materia = new Subject { Id = Guid.NewGuid(), Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = DateTime.UtcNow };
        await subjects.AddAsync(materia);

        var topics = new FakeRepository<Topic>();
        var tema = new Topic { Id = Guid.NewGuid(), SubjectId = materia.Id, Name = "[TEST] Tema", CreatedAt = DateTime.UtcNow };
        await topics.AddAsync(tema);

        var sessions = new FakeRepository<PomodoroSession>();
        var servicio = ServicioDePomodoro(sessions, subjects, topics);

        await servicio.StartAsync(new StartPomodoroDto(materia.Id, tema.Id));

        Assert.Equal(PomodoroStatus.InProgress, sessions.Items.Single().Status);
    }
}
