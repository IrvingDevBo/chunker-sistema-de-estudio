using System.Net.Http.Json;
using Chunker.Application.DTOs.Notes;
using Chunker.Domain.Entities;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 8.2 (spec connection-questions): <c>POST /api/subjects/{id}/connection-prompt</c> arma el prompt
/// de conexión (nombra los temas elegidos) o el de búsqueda profunda (sin temas).
/// </summary>
public class ConnectionPromptEndpointTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Con_Temas_Devuelve_El_Prompt_De_Conexion_Que_Los_Nombra()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (materia, t1, t2) = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var resp = await cliente.PostAsJsonAsync($"/api/subjects/{materia}/connection-prompt",
            new ConnectionPromptRequestDto(new() { t1, t2 }));

        var dto = (await resp.Content.ReadFromJsonAsync<TutorReviewDto>())!;
        Assert.Contains("[TEST] Tema uno", dto.Prompt);
        Assert.Contains("[TEST] Tema dos", dto.Prompt);
    }

    [Fact]
    public async Task Sin_Temas_Devuelve_El_Prompt_De_Busqueda_Profunda()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (materia, _, _) = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var resp = await cliente.PostAsJsonAsync($"/api/subjects/{materia}/connection-prompt",
            new ConnectionPromptRequestDto(null));

        var dto = (await resp.Content.ReadFromJsonAsync<TutorReviewDto>())!;
        Assert.Contains("escenarios reales", dto.Prompt, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<(Guid Materia, Guid T1, Guid T2)> SembrarAsync(ChunkerWebApplicationFactory fabrica)
    {
        var materia = Guid.NewGuid();
        var t1 = Guid.NewGuid();
        var t2 = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = t1, SubjectId = materia, Name = "[TEST] Tema uno", CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = t2, SubjectId = materia, Name = "[TEST] Tema dos", CreatedAt = Ahora });
            return Task.CompletedTask;
        });
        return (materia, t1, t2);
    }
}
