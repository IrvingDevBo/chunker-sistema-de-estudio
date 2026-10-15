using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;

namespace Chunker.Tests;

/// <summary>
/// Test de ENDPOINTS de las mezclas guardadas (tarea 4.4, spec scoped-review, "Administrar las mezclas"):
/// <c>POST /api/review-mixes</c> (crear, 201), <c>GET /api/review-mixes</c> (listar con sus materias) y
/// <c>DELETE /api/review-mixes/{id}</c> (borrar, 204).
///
/// CONCEPTO: test de integración. Recorre routing, [Authorize] (reemplazado por la auth de prueba),
/// binding del body JSON, validación, el servicio y SQLite temporal. Valida el CONTRATO HTTP que ve el
/// frontend, no solo el DTO en memoria.
/// POR QUÉ una fábrica NUEVA por test: los conteos exactos (listado vacío tras borrar, materias intactas)
/// se romperían si un test dejara mezclas o tarjetas que el siguiente vería.
/// </summary>
public class ReviewMixesEndpointTests
{
    private const string Ruta = "/api/review-mixes";

    [Fact]
    public async Task Post_Crea_La_Mezcla_Con_201_Y_Devuelve_Nombre_Y_Materias()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materias = await SembrarMateriasAsync(fabrica);

        var cliente = fabrica.CreateClient();
        var respuesta = await cliente.PostAsJsonAsync(Ruta, new
        {
            name = "[TEST] Programación",
            subjectIds = new[] { materias.A, materias.B },
        });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal("[TEST] Programación", json.RootElement.GetProperty("name").GetString());
        Assert.Equal(
            new HashSet<Guid> { materias.A, materias.B },
            json.RootElement.GetProperty("subjectIds").EnumerateArray().Select(e => e.GetGuid()).ToHashSet());
    }

    [Fact]
    public async Task Get_Lista_Las_Mezclas_Guardadas_Con_Sus_Materias()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materias = await SembrarMateriasAsync(fabrica);
        var mezclaId = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            // Mezcla sembrada directo en la base: el GET se prueba aislado del POST.
            db.ReviewMixes.Add(new ReviewMix
            {
                Id = mezclaId,
                Name = "[TEST] Programación",
                Subjects = new List<ReviewMixSubject>
                {
                    new() { ReviewMixId = mezclaId, SubjectId = materias.A },
                    new() { ReviewMixId = mezclaId, SubjectId = materias.B },
                },
            });
            return Task.CompletedTask;
        });

        var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync(Ruta);

        respuesta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var mezclas = json.RootElement.EnumerateArray().ToList();
        var mezcla = Assert.Single(mezclas);
        Assert.Equal(mezclaId, mezcla.GetProperty("id").GetGuid());
        Assert.Equal("[TEST] Programación", mezcla.GetProperty("name").GetString());
        Assert.Equal(
            new HashSet<Guid> { materias.A, materias.B },
            mezcla.GetProperty("subjectIds").EnumerateArray().Select(e => e.GetGuid()).ToHashSet());
    }

    [Fact]
    public async Task Delete_Devuelve_204_Quita_La_Mezcla_De_La_Lista_Y_No_Borra_Materias_Ni_Tarjetas()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materias = await SembrarMateriasAsync(fabrica);
        var cliente = fabrica.CreateClient();
        var creada = await cliente.PostAsJsonAsync(Ruta, new
        {
            name = "[TEST] Programación",
            subjectIds = new[] { materias.A, materias.B },
        });
        var id = (await creada.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var respuesta = await cliente.DeleteAsync($"{Ruta}/{id}");

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        var lista = await cliente.GetAsync(Ruta);
        lista.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await lista.Content.ReadAsStringAsync());
        Assert.Equal(0, json.RootElement.GetArrayLength());

        // CONCEPTO: verificación por ESTADO de la base (no por inyección): tras borrar la mezcla, sus
        // materias y la tarjeta sembrada siguen ahí, y solo desaparecen las filas de la mezcla y su puente.
        int materiasEnBd = -1, tarjetasEnBd = -1, mezclasEnBd = -1, puenteEnBd = -1;
        await fabrica.SeedAsync(db =>
        {
            materiasEnBd = db.Subjects.Count();
            tarjetasEnBd = db.Cards.Count();
            mezclasEnBd = db.ReviewMixes.Count();
            puenteEnBd = db.ReviewMixSubjects.Count();
            return Task.CompletedTask;
        });
        Assert.Equal(2, materiasEnBd);
        Assert.Equal(1, tarjetasEnBd);
        Assert.Equal(0, mezclasEnBd);
        Assert.Equal(0, puenteEnBd);
    }

    [Fact]
    public async Task Post_Con_Nombre_Vacio_Devuelve_400_Y_No_Guarda_Nada()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materias = await SembrarMateriasAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync(Ruta, new
        {
            name = "   ",
            subjectIds = new[] { materias.A },
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var lista = await cliente.GetAsync(Ruta);
        using var json = JsonDocument.Parse(await lista.Content.ReadAsStringAsync());
        Assert.Equal(0, json.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task Post_Sin_Materias_Devuelve_400_Y_No_Guarda_Nada()
    {
        // CONCEPTO: una mezcla sin materias se confundiría con "sin filtro" (design D4); por eso se rechaza.
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarMateriasAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync(Ruta, new
        {
            name = "[TEST] Mezcla vacía",
            subjectIds = Array.Empty<Guid>(),
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        var lista = await cliente.GetAsync(Ruta);
        using var json = JsonDocument.Parse(await lista.Content.ReadAsStringAsync());
        Assert.Equal(0, json.RootElement.GetArrayLength());
    }

    // ------------------------------ ayudas ------------------------------

    private sealed record MateriasSembradas(Guid A, Guid B);

    /// <summary>
    /// Materias A y B con una tarjeta vencida en A (para que el borrado tenga contenido que proteger).
    /// </summary>
    private static async Task<MateriasSembradas> SembrarMateriasAsync(ChunkerWebApplicationFactory fabrica)
    {
        // Momento de referencia truncado al segundo: evita diferencias de precisión al ida y vuelta por SQLite/JSON.
        var now = DateTime.UtcNow;
        now = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
        var datos = new MateriasSembradas(Guid.NewGuid(), Guid.NewGuid());

        await fabrica.SeedAsync(db =>
        {
            db.Subjects.Add(NewSubject(datos.A, "[TEST] Materia A", now));
            db.Subjects.Add(NewSubject(datos.B, "[TEST] Materia B", now));

            var topic = new Topic
            {
                Id = Guid.NewGuid(),
                SubjectId = datos.A,
                Name = "[TEST] Tema",
                CreatedAt = now,
            };
            var note = new Note
            {
                Id = Guid.NewGuid(),
                TopicId = topic.Id,
                Title = "[TEST] Nota",
                Body = "[TEST] cuerpo",
                CreatedAt = now,
            };
            var card = new Card
            {
                Id = Guid.NewGuid(),
                NoteId = note.Id,
                Question = "[TEST] pregunta",
                Answer = "[TEST] respuesta",
                CreatedAt = now,
            };
            db.Topics.Add(topic);
            db.Notes.Add(note);
            db.Cards.Add(card);
            db.ReviewSchedules.Add(new ReviewSchedule
            {
                Id = Guid.NewGuid(),
                CardId = card.Id,
                Interval = 10,
                NextReview = now.AddDays(-1),
            });
            return Task.CompletedTask;
        });

        return datos;
    }

    private static Subject NewSubject(Guid id, string name, DateTime now) => new()
    {
        Id = id,
        Name = name,
        Type = SubjectType.Study,
        CreatedAt = now,
    };
}
