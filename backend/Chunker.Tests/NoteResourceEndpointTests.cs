using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Application.Services;
using Chunker.Domain.Entities;

namespace Chunker.Tests;

/// <summary>
/// Spec note-resource (A2a, tarea 4.2). El Recurso de la nota:
/// <list type="bullet">
/// <item>se guarda y se relee IGUAL, sin recortar ni normalizar espacios;</item>
/// <item>una edición de contenido que no lo manda (sin <c>resource</c>) lo conserva;</item>
/// <item>un texto vacío lo quita;</item>
/// <item>NO sale en el .md de Obsidian ni en el export del vault (caracterización: nace en verde).</item>
/// </list>
/// CONCEPTO: test de integración de endpoint sobre SQLite temporal, como <c>VaultCamposEditablesTests</c>.
/// </summary>
public class NoteResourceEndpointTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    // Con espacios dobles, saltos de línea y espacio final: si algo recorta o normaliza, el test lo ve.
    private const string RecursoPegado = "[TEST] Transcripción:  primera línea\n\n  - apunte con espacio final \n";

    [Fact]
    public async Task Guardar_Y_Releer_El_Recurso_Devuelve_El_Mismo_Texto()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var notaId = await SembrarNotaAsync(fabrica, recurso: null);
        var cliente = fabrica.CreateClient();

        var put = await cliente.PutAsJsonAsync($"/api/notes/{notaId}",
            new { title = "[TEST] Nota con recurso", body = "[TEST] cuerpo", resource = RecursoPegado });

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var get = await cliente.GetFromJsonAsync<JsonElement>($"/api/notes/{notaId}");
        Assert.Equal(RecursoPegado, get.GetProperty("resource").GetString());
    }

    [Fact]
    public async Task Editar_El_Contenido_Sin_Recurso_Conserva_El_Recurso_Existente()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var notaId = await SembrarNotaAsync(fabrica, recurso: RecursoPegado);
        var cliente = fabrica.CreateClient();

        // Edición de título y cuerpo, sin mandar resource: el Recurso no se toca.
        await cliente.PutAsJsonAsync($"/api/notes/{notaId}", new { title = "[TEST] Renombrada", body = "[TEST] otro cuerpo" });

        var get = await cliente.GetFromJsonAsync<JsonElement>($"/api/notes/{notaId}");
        Assert.Equal(RecursoPegado, get.GetProperty("resource").GetString());
    }

    [Fact]
    public async Task Recurso_Vacio_Lo_Quita()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var notaId = await SembrarNotaAsync(fabrica, recurso: RecursoPegado);
        var cliente = fabrica.CreateClient();

        await cliente.PutAsJsonAsync($"/api/notes/{notaId}", new { title = "[TEST] Nota", body = "[TEST] cuerpo", resource = "   " });

        var get = await cliente.GetFromJsonAsync<JsonElement>($"/api/notes/{notaId}");
        Assert.Equal(JsonValueKind.Null, get.GetProperty("resource").ValueKind);
    }

    [Fact]
    public async Task Recurso_Mayor_Al_Tope_Se_Rechaza_Con_400()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var notaId = await SembrarNotaAsync(fabrica, recurso: null);
        var cliente = fabrica.CreateClient();

        var put = await cliente.PutAsJsonAsync($"/api/notes/{notaId}",
            new { title = "[TEST] Nota", body = "[TEST] cuerpo", resource = new string('x', 100_001) });

        Assert.Equal(HttpStatusCode.BadRequest, put.StatusCode);
    }

    // Caracterización: el exportador ya no conoce el Recurso, así que no puede filtrarlo. Nace en verde.
    [Fact]
    public void El_Markdown_De_Obsidian_No_Incluye_El_Recurso()
    {
        var nota = new Note
        {
            Id = Guid.NewGuid(),
            TopicId = Guid.NewGuid(),
            Title = "[TEST] Nota",
            Body = "[TEST] cuerpo",
            CreatedAt = Ahora,
            Resource = RecursoPegado,
        };

        var markdown = NoteMarkdownExporter.Generate(nota);

        Assert.DoesNotContain("Transcripción", markdown);
        Assert.DoesNotContain("apunte con espacio final", markdown);
    }

    private static async Task<Guid> SembrarNotaAsync(ChunkerWebApplicationFactory fabrica, string? recurso)
    {
        var notaId = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var materiaId = Guid.NewGuid();
            var temaId = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materiaId, Name = "[TEST] Materia recurso", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = temaId, SubjectId = materiaId, Name = "[TEST] Tema recurso", CreatedAt = Ahora });
            db.Notes.Add(new Note
            {
                Id = notaId,
                TopicId = temaId,
                Title = "[TEST] Nota",
                Body = "[TEST] cuerpo",
                CreatedAt = Ahora,
                Resource = recurso,
            });
            return Task.CompletedTask;
        });
        return notaId;
    }
}
