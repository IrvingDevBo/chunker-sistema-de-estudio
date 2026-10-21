using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Domain.Entities;

namespace Chunker.Tests;

/// <summary>
/// Test de ENDPOINTS para editar los campos que el puente al vault necesita (change add-vault-export, tarea 6.2):
/// <list type="bullet">
/// <item><c>PUT /api/subjects/{id}</c> acepta <c>courseUrl</c>: se guarda, se lee y "" lo borra;</item>
/// <item>sin <c>courseUrl</c> en el PUT la URL existente se conserva (como <c>type</c>, no se degrada);</item>
/// <item><c>PUT /api/notes/{id}</c> acepta <c>isReference</c>: se guarda y se lee en <c>NoteDto</c>;</item>
/// <item>sin <c>isReference</c> en el PUT la marca existente se conserva (la edición de contenido no la borra).</item>
/// </list>
///
/// CONCEPTO: test de integración de endpoint sobre SQLite temporal (la misma fábrica que el resto de la API).
/// POR QUÉ: lo que cuenta es el CONTRATO HTTP que ve el frontend. Si el DTO no expone el campo, el
/// frontend no puede mostrarlo ni editarlo, y el exportador no tendría de dónde leer course_url / reference.
/// </summary>
public class VaultCamposEditablesTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task PutSubject_Con_CourseUrl_La_Guarda_Y_La_Devuelve_En_El_GET()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materiaId = await SembrarMateriaAsync(fabrica, courseUrl: null);
        var cliente = fabrica.CreateClient();

        var put = await cliente.PutAsJsonAsync($"/api/subjects/{materiaId}",
            new { name = "[TEST] Materia vault", courseUrl = "https://curso.test/algebra" });

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var get = await cliente.GetFromJsonAsync<JsonElement>($"/api/subjects/{materiaId}");
        Assert.Equal("https://curso.test/algebra", get.GetProperty("courseUrl").GetString());
    }

    [Fact]
    public async Task PutSubject_Sin_CourseUrl_Conserva_La_Existente()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materiaId = await SembrarMateriaAsync(fabrica, courseUrl: "https://curso.test/previa");
        var cliente = fabrica.CreateClient();

        await cliente.PutAsJsonAsync($"/api/subjects/{materiaId}", new { name = "[TEST] Materia renombrada" });

        var get = await cliente.GetFromJsonAsync<JsonElement>($"/api/subjects/{materiaId}");
        Assert.Equal("https://curso.test/previa", get.GetProperty("courseUrl").GetString());
    }

    [Fact]
    public async Task PutSubject_Con_CourseUrl_Vacia_La_Borra()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materiaId = await SembrarMateriaAsync(fabrica, courseUrl: "https://curso.test/previa");
        var cliente = fabrica.CreateClient();

        await cliente.PutAsJsonAsync($"/api/subjects/{materiaId}", new { name = "[TEST] Materia vault", courseUrl = "" });

        var get = await cliente.GetFromJsonAsync<JsonElement>($"/api/subjects/{materiaId}");
        Assert.Equal(JsonValueKind.Null, get.GetProperty("courseUrl").ValueKind);
    }

    [Fact]
    public async Task PutNote_Con_IsReference_Lo_Guarda_Y_Lo_Devuelve_En_El_GET()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var notaId = await SembrarNotaAsync(fabrica, esReferencia: false);
        var cliente = fabrica.CreateClient();

        var put = await cliente.PutAsJsonAsync($"/api/notes/{notaId}",
            new { title = "[TEST] Nota vault", body = "[TEST] cuerpo", isReference = true });

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var get = await cliente.GetFromJsonAsync<JsonElement>($"/api/notes/{notaId}");
        Assert.True(get.GetProperty("isReference").GetBoolean());
    }

    [Fact]
    public async Task PutNote_Sin_IsReference_Conserva_La_Marca_Existente()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var notaId = await SembrarNotaAsync(fabrica, esReferencia: true);
        var cliente = fabrica.CreateClient();

        await cliente.PutAsJsonAsync($"/api/notes/{notaId}", new { title = "[TEST] Nota vault", body = "[TEST] editada" });

        var get = await cliente.GetFromJsonAsync<JsonElement>($"/api/notes/{notaId}");
        Assert.True(get.GetProperty("isReference").GetBoolean());
    }

    private static async Task<Guid> SembrarMateriaAsync(ChunkerWebApplicationFactory fabrica, string? courseUrl)
    {
        var materiaId = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            db.Subjects.Add(new Subject
            {
                Id = materiaId,
                Name = "[TEST] Materia vault",
                Type = SubjectType.Study,
                CreatedAt = Ahora,
                CourseUrl = courseUrl,
            });
            return Task.CompletedTask;
        });
        return materiaId;
    }

    private static async Task<Guid> SembrarNotaAsync(ChunkerWebApplicationFactory fabrica, bool esReferencia)
    {
        var notaId = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var materiaId = Guid.NewGuid();
            var temaId = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materiaId, Name = "[TEST] Materia vault", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = temaId, SubjectId = materiaId, Name = "[TEST] Tema vault", CreatedAt = Ahora });
            db.Notes.Add(new Note
            {
                Id = notaId,
                TopicId = temaId,
                Title = "[TEST] Nota vault",
                Body = "[TEST] cuerpo",
                CreatedAt = Ahora,
                IsReference = esReferencia,
            });
            return Task.CompletedTask;
        });
        return notaId;
    }
}
