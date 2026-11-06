using System.Net.Http.Json;
using Chunker.Application.DTOs.Pomodoros;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Change flujos-diarios-completos, tarea 2.11 (spec pomodoro, D17): el registro de sesiones trae el estado
/// de cada entrada. Una sesión <c>Incompleto</c> con texto aparece con <c>Status = "Incompleto"</c>; una
/// <c>Completo</c>, con <c>"Completo"</c>.
/// </summary>
public class JournalStatusTests
{
    [Fact]
    public async Task Sesion_Incompleta_Con_Texto_Aparece_Con_Su_Estado()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materia = await SembrarAsync(fabrica, PomodoroStatus.Incomplete, "Me interrumpieron a la mitad");
        var cliente = fabrica.CreateClient();

        var registro = await cliente.GetFromJsonAsync<List<JournalEntryDto>>($"/api/subjects/{materia}/bitacora");

        var entrada = Assert.Single(registro!);
        Assert.Equal("Incompleto", entrada.Status);
    }

    [Fact]
    public async Task Sesion_Completa_Trae_Estado_Completo()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materia = await SembrarAsync(fabrica, PomodoroStatus.Complete, "Terminé el bloque");
        var cliente = fabrica.CreateClient();

        var registro = await cliente.GetFromJsonAsync<List<JournalEntryDto>>($"/api/subjects/{materia}/bitacora");

        Assert.Equal("Completo", Assert.Single(registro!).Status);
    }

    private static async Task<Guid> SembrarAsync(ChunkerWebApplicationFactory fabrica, PomodoroStatus estado, string texto)
    {
        var materia = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var tema = Guid.NewGuid();
            var ahora = DateTime.UtcNow;
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = ahora });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = ahora });
            db.PomodoroSessions.Add(new PomodoroSession
            {
                Id = Guid.NewGuid(), SubjectId = materia, TopicId = tema, FocusPhaseMin = 25, NotesPhaseMin = 5,
                OffScreenPhaseMin = 3, StartedAt = ahora.AddMinutes(-30), CompletedAt = ahora, Status = estado,
                Journal = texto,
            });
            return Task.CompletedTask;
        });
        return materia;
    }
}
