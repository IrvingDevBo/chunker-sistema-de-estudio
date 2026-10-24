using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Domain.Entities;

namespace Chunker.Tests;

/// <summary>
/// Spec note-resource (A2b, tarea 4.4): "Recolectar recursos" arma un Markdown con un <c>## título</c>
/// por cada nota que tiene Recurso, en el mismo orden en que la app lista las notas, y omite las notas
/// sin Recurso. Es un texto para copiar: no escribe archivos ni toca el export al Second Brain.
/// </summary>
public class NoteResourcesMarkdownEndpointTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Recursos_Del_Tema_Arman_Un_Markdown_Con_Una_Seccion_Por_Nota_Con_Recurso()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var temaId = await SembrarTemaAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var resp = await cliente.GetAsync($"/api/topics/{temaId}/resources");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var dto = await resp.Content.ReadFromJsonAsync<JsonElement>();
        var markdown = dto.GetProperty("markdown").GetString()!;
        // Dos notas con Recurso (la del medio no tiene): dos secciones, y la sin Recurso no aparece.
        Assert.Equal(2, dto.GetProperty("cantidad").GetInt32());
        Assert.Contains("## [TEST] Nota reciente", markdown);
        Assert.Contains("## [TEST] Nota antigua", markdown);
        Assert.DoesNotContain("[TEST] Nota sin recurso", markdown);
        Assert.Contains("[TEST] Recurso reciente", markdown);
        Assert.Contains("[TEST] Recurso antiguo", markdown);
    }

    [Fact]
    public async Task Recursos_Siguen_El_Orden_En_Que_La_App_Lista_Las_Notas()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var temaId = await SembrarTemaAsync(fabrica);
        var cliente = fabrica.CreateClient();

        // La lista por tema va "más recientes primero": la reciente debe ir antes que la antigua.
        var markdown = (await cliente.GetFromJsonAsync<JsonElement>($"/api/topics/{temaId}/resources"))
            .GetProperty("markdown").GetString()!;

        Assert.True(markdown.IndexOf("## [TEST] Nota reciente", StringComparison.Ordinal)
            < markdown.IndexOf("## [TEST] Nota antigua", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Recursos_De_La_Materia_Incluyen_Las_Notas_De_Todos_Sus_Temas()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materiaId = await SembrarMateriaConDosTemasAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var dto = await cliente.GetFromJsonAsync<JsonElement>($"/api/subjects/{materiaId}/resources");

        Assert.Equal(2, dto.GetProperty("cantidad").GetInt32());
        var markdown = dto.GetProperty("markdown").GetString()!;
        Assert.Contains("## [TEST] Nota del tema uno", markdown);
        Assert.Contains("## [TEST] Nota del tema dos", markdown);
    }

    [Fact]
    public async Task Tema_Sin_Recursos_Devuelve_Cero_Y_Markdown_Vacio()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var temaId = Guid.NewGuid();
        await SembrarTemaVacioAsync(fabrica, temaId);
        var cliente = fabrica.CreateClient();

        var dto = await cliente.GetFromJsonAsync<JsonElement>($"/api/topics/{temaId}/resources");

        Assert.Equal(0, dto.GetProperty("cantidad").GetInt32());
        Assert.Equal(string.Empty, dto.GetProperty("markdown").GetString());
    }

    // ---------- Siembra ----------

    private static async Task<Guid> SembrarTemaAsync(ChunkerWebApplicationFactory fabrica)
    {
        var temaId = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var materiaId = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materiaId, Name = "[TEST] Materia recursos", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = temaId, SubjectId = materiaId, Name = "[TEST] Tema recursos", CreatedAt = Ahora });
            db.Notes.Add(new Note { Id = Guid.NewGuid(), TopicId = temaId, Title = "[TEST] Nota antigua", Body = "x", CreatedAt = Ahora, Resource = "[TEST] Recurso antiguo" });
            db.Notes.Add(new Note { Id = Guid.NewGuid(), TopicId = temaId, Title = "[TEST] Nota sin recurso", Body = "x", CreatedAt = Ahora.AddDays(1) });
            db.Notes.Add(new Note { Id = Guid.NewGuid(), TopicId = temaId, Title = "[TEST] Nota reciente", Body = "x", CreatedAt = Ahora.AddDays(2), Resource = "[TEST] Recurso reciente" });
            return Task.CompletedTask;
        });
        return temaId;
    }

    private static async Task<Guid> SembrarMateriaConDosTemasAsync(ChunkerWebApplicationFactory fabrica)
    {
        var materiaId = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            db.Subjects.Add(new Subject { Id = materiaId, Name = "[TEST] Materia dos temas", Type = SubjectType.Study, CreatedAt = Ahora });
            foreach (var (nombre, titulo) in new[] { ("[TEST] Tema uno", "[TEST] Nota del tema uno"), ("[TEST] Tema dos", "[TEST] Nota del tema dos") })
            {
                var temaId = Guid.NewGuid();
                db.Topics.Add(new Topic { Id = temaId, SubjectId = materiaId, Name = nombre, CreatedAt = Ahora });
                db.Notes.Add(new Note { Id = Guid.NewGuid(), TopicId = temaId, Title = titulo, Body = "x", CreatedAt = Ahora, Resource = "[TEST] Fuente de " + titulo });
            }
            return Task.CompletedTask;
        });
        return materiaId;
    }

    private static async Task SembrarTemaVacioAsync(ChunkerWebApplicationFactory fabrica, Guid temaId)
    {
        await fabrica.SeedAsync(db =>
        {
            var materiaId = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materiaId, Name = "[TEST] Materia vacía", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = temaId, SubjectId = materiaId, Name = "[TEST] Tema vacío", CreatedAt = Ahora });
            db.Notes.Add(new Note { Id = Guid.NewGuid(), TopicId = temaId, Title = "[TEST] Nota sin recurso", Body = "x", CreatedAt = Ahora });
            return Task.CompletedTask;
        });
    }
}
