using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chunker.Tests;

/// <summary>
/// Change note-pomodoro-origin, tarea 1.1/1.2 (spec note-origin). Cubre que una nota creada vía
/// POST /api/notes queda asociada a la sesión de pomodoro que mandó el cliente (si existe), y que
/// queda SIN asociación (null) cuando no se manda el campo o cuando apunta a una sesión inexistente
/// (la creación no debe fallar por eso). Solo cubre la PERSISTENCIA del origen; la proyección de
/// lectura (fecha + tema) es la tarea 2.x, fuera de este archivo.
/// </summary>
public class NotePomodoroOriginTests : IClassFixture<ChunkerWebApplicationFactory>
{
    private readonly ChunkerWebApplicationFactory _factory;

    public NotePomodoroOriginTests(ChunkerWebApplicationFactory factory) => _factory = factory;

    private async Task<(Guid topicId, Guid sessionId)> SeedTopicConSesionAsync()
    {
        var subjectId = Guid.NewGuid();
        var topicId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var ahora = DateTime.UtcNow;

        await _factory.SeedAsync(db =>
        {
            db.Subjects.Add(new Subject { Id = subjectId, Name = "[TEST] Materia", CreatedAt = ahora });
            db.Topics.Add(new Topic { Id = topicId, SubjectId = subjectId, Name = "[TEST] Tema", CreatedAt = ahora });
            db.PomodoroSessions.Add(new PomodoroSession
            {
                Id = sessionId,
                SubjectId = subjectId,
                TopicId = topicId,
                FocusPhaseMin = 25,
                NotesPhaseMin = 5,
                OffScreenPhaseMin = 3,
                StartedAt = ahora,
                Status = PomodoroStatus.InProgress
            });
            return Task.CompletedTask;
        });

        return (topicId, sessionId);
    }

    [Fact]
    public async Task Crear_Nota_Con_PomodoroSessionId_Valido_Queda_Asociada_A_Esa_Sesion()
    {
        var (topicId, sessionId) = await SeedTopicConSesionAsync();
        var cliente = _factory.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync("/api/notes", new
        {
            TopicId = topicId,
            Title = "[TEST] Nota con origen",
            Body = "[TEST] cuerpo",
            Metaphor = (string?)null,
            Difficulty = (int?)null,
            PomodoroSessionId = sessionId
        });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var creada = await respuesta.Content.ReadFromJsonAsync<JsonElementNote>();
        Assert.NotNull(creada);

        // Se verifica contra la base (no solo el DTO): el campo es el que persiste, no un eco del request.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        var nota = await db.Notes.SingleAsync(n => n.Id == creada!.Id);
        Assert.Equal(sessionId, nota.PomodoroSessionId);
    }

    [Fact]
    public async Task Crear_Nota_Sin_PomodoroSessionId_Queda_Sin_Asociacion()
    {
        var (topicId, _) = await SeedTopicConSesionAsync();
        var cliente = _factory.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync("/api/notes", new
        {
            TopicId = topicId,
            Title = "[TEST] Nota sin origen",
            Body = "[TEST] cuerpo",
            Metaphor = (string?)null,
            Difficulty = (int?)null
        });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var creada = await respuesta.Content.ReadFromJsonAsync<JsonElementNote>();
        Assert.NotNull(creada);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        var nota = await db.Notes.SingleAsync(n => n.Id == creada!.Id);
        Assert.Null(nota.PomodoroSessionId);
    }

    [Fact]
    public async Task Crear_Nota_Con_PomodoroSessionId_Inexistente_Queda_Sin_Asociacion_Y_No_Falla()
    {
        var (topicId, _) = await SeedTopicConSesionAsync();
        var cliente = _factory.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync("/api/notes", new
        {
            TopicId = topicId,
            Title = "[TEST] Nota con sesion inexistente",
            Body = "[TEST] cuerpo",
            Metaphor = (string?)null,
            Difficulty = (int?)null,
            PomodoroSessionId = Guid.NewGuid()
        });

        // La creación de la nota NO debe fallar por un id de sesión que no existe.
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var creada = await respuesta.Content.ReadFromJsonAsync<JsonElementNote>();
        Assert.NotNull(creada);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        var nota = await db.Notes.SingleAsync(n => n.Id == creada!.Id);
        Assert.Null(nota.PomodoroSessionId);
    }

    // ---------------------------------------------------------------------------------------------
    // Tarea 2.1/2.2 (spec note-origin): proyección de LECTURA del origen (fecha + tema de la sesión,
    // JAMÁS minutos/duración — LHTL ficha 14, ilusión de productividad). Se verifica contra el JSON
    // crudo de GET /api/notes/{id} (no un DTO tipado), mismo estilo que SubjectNotesEndpointTests.
    // ---------------------------------------------------------------------------------------------

    [Fact]
    public async Task GetNota_Con_Sesion_Con_Tema_Expone_Fecha_Y_Nombre_Del_Tema()
    {
        var (topicId, sessionId) = await SeedTopicConSesionAsync();
        var notaId = Guid.NewGuid();
        var ahora = DateTime.UtcNow;

        await _factory.SeedAsync(db =>
        {
            db.Notes.Add(new Note
            {
                Id = notaId,
                TopicId = topicId,
                Title = "[TEST] Nota con origen completo",
                Body = "[TEST] cuerpo",
                CreatedAt = ahora,
                PomodoroSessionId = sessionId,
            });
            return Task.CompletedTask;
        });

        var respuesta = await _factory.CreateClient().GetAsync($"/api/notes/{notaId}");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var raiz = json.RootElement;

        Assert.Equal(JsonValueKind.String, raiz.GetProperty("pomodoroStartedAt").ValueKind);
        Assert.Equal("[TEST] Tema", raiz.GetProperty("pomodoroTopicName").GetString());
        AssertSinCamposDeDuracion(raiz);
    }

    [Fact]
    public async Task GetNota_Sin_Sesion_Expone_Origen_Vacio()
    {
        var subjectId = Guid.NewGuid();
        var topicId = Guid.NewGuid();
        var notaId = Guid.NewGuid();
        var ahora = DateTime.UtcNow;

        await _factory.SeedAsync(db =>
        {
            db.Subjects.Add(new Subject { Id = subjectId, Name = "[TEST] Materia", CreatedAt = ahora });
            db.Topics.Add(new Topic { Id = topicId, SubjectId = subjectId, Name = "[TEST] Tema", CreatedAt = ahora });
            db.Notes.Add(new Note
            {
                Id = notaId,
                TopicId = topicId,
                Title = "[TEST] Nota sin origen",
                Body = "[TEST] cuerpo",
                CreatedAt = ahora,
                PomodoroSessionId = null,
            });
            return Task.CompletedTask;
        });

        var respuesta = await _factory.CreateClient().GetAsync($"/api/notes/{notaId}");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var raiz = json.RootElement;

        Assert.Equal(JsonValueKind.Null, raiz.GetProperty("pomodoroStartedAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, raiz.GetProperty("pomodoroTopicName").ValueKind);
        AssertSinCamposDeDuracion(raiz);
    }

    [Fact]
    public async Task GetNota_Con_Sesion_Cuyo_Tema_Ya_No_Existe_Expone_Solo_La_Fecha()
    {
        var subjectId = Guid.NewGuid();
        var topicIdDeLaNota = Guid.NewGuid();
        // Id de un tema que NUNCA se inserta: simula el estado "tema ya inexistente" que la
        // sesión dejó huérfano (p. ej. si en algún momento se borró por fuera de la cascada normal).
        // Es un estado defensivo, no uno alcanzable por el flujo normal de la app (borrar un Topic
        // cascadea y borra también sus PomodoroSessions) — el mapeo debe tolerarlo sin reventar.
        var topicIdInexistenteId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        var notaId = Guid.NewGuid();
        var ahora = DateTime.UtcNow;

        // Siembra con scope propio (no SeedAsync, que guarda DESPUÉS de la lambda): la sesión
        // referencia un tema que NO existe, así que el FK se apaga SOLO para este guardado y se
        // restaura en finally, para que la conexión vuelva al pool con el FK activo.
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
            db.Subjects.Add(new Subject { Id = subjectId, Name = "[TEST] Materia", CreatedAt = ahora });
            db.Topics.Add(new Topic { Id = topicIdDeLaNota, SubjectId = subjectId, Name = "[TEST] Tema de la nota", CreatedAt = ahora });
            db.Notes.Add(new Note
            {
                Id = notaId,
                TopicId = topicIdDeLaNota,
                Title = "[TEST] Nota con sesion de tema huerfano",
                Body = "[TEST] cuerpo",
                CreatedAt = ahora,
                PomodoroSessionId = sessionId,
            });
            db.PomodoroSessions.Add(new PomodoroSession
            {
                Id = sessionId,
                SubjectId = subjectId,
                TopicId = topicIdInexistenteId,
                FocusPhaseMin = 25,
                NotesPhaseMin = 5,
                OffScreenPhaseMin = 3,
                StartedAt = ahora,
                Status = PomodoroStatus.InProgress,
            });

            await db.Database.OpenConnectionAsync();
            try
            {
                await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = OFF;");
                await db.SaveChangesAsync();
            }
            finally
            {
                await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = ON;");
                await db.Database.CloseConnectionAsync();
            }
        }

        var respuesta = await _factory.CreateClient().GetAsync($"/api/notes/{notaId}");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var raiz = json.RootElement;

        Assert.Equal(JsonValueKind.String, raiz.GetProperty("pomodoroStartedAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, raiz.GetProperty("pomodoroTopicName").ValueKind);
        AssertSinCamposDeDuracion(raiz);
    }

    // El origen SOLO muestra fecha + tema (nunca minutos/duración — LHTL ficha 14).
    private static void AssertSinCamposDeDuracion(JsonElement raiz)
    {
        foreach (var propiedad in raiz.EnumerateObject())
        {
            var nombre = propiedad.Name.ToLowerInvariant();
            Assert.DoesNotContain("min", nombre);
            Assert.DoesNotContain("duration", nombre);
            Assert.DoesNotContain("duracion", nombre);
            Assert.DoesNotContain("sec", nombre);
        }
    }

    // ---------------------------------------------------------------------------------------------
    // Pasada TESTER (casos borde, independiente): refuerzan el código YA implementado y en verde.
    // No tocan producción; si alguno falla, es un hallazgo para que Irving decida.
    // ---------------------------------------------------------------------------------------------

    /// <summary>
    /// Spec note-origin, escenario "Editar la nota no cambia su origen". UpdateNoteDto NO declara
    /// PomodoroSessionId (ver backend\Chunker.Application\DTOs\Notes\UpdateNoteDto.cs), así que ni
    /// siquiera hay forma de mandarlo por el DTO tipado; este test manda el campo en el JSON CRUDO
    /// del PUT (de más, por fuera del DTO) para confirmar que el model binder lo descarta y el
    /// origen fijado al crear la nota sobrevive intacto a la edición.
    /// </summary>
    [Fact]
    public async Task Editar_Nota_Enviando_PomodoroSessionId_En_El_Json_No_Cambia_Su_Origen()
    {
        var (topicId, sessionId) = await SeedTopicConSesionAsync();
        var cliente = _factory.CreateClient();

        var creacion = await cliente.PostAsJsonAsync("/api/notes", new
        {
            TopicId = topicId,
            Title = "[TEST] Nota a editar",
            Body = "[TEST] cuerpo original",
            Metaphor = (string?)null,
            Difficulty = (int?)null,
            PomodoroSessionId = sessionId
        });
        Assert.Equal(HttpStatusCode.Created, creacion.StatusCode);
        var creada = await creacion.Content.ReadFromJsonAsync<JsonElementNote>();

        // PUT con un pomodoroSessionId DISTINTO (y además null como variante), de más en el JSON:
        // UpdateNoteDto no tiene esa propiedad, así que el model binder debe ignorarlo sin error.
        var edicion = await cliente.PutAsJsonAsync($"/api/notes/{creada!.Id}", new
        {
            Title = "[TEST] Nota editada",
            Body = "[TEST] cuerpo editado",
            Metaphor = (string?)null,
            Difficulty = (int?)null,
            PomodoroSessionId = Guid.NewGuid()
        });
        Assert.Equal(HttpStatusCode.OK, edicion.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        var nota = await db.Notes.SingleAsync(n => n.Id == creada.Id);
        Assert.Equal(sessionId, nota.PomodoroSessionId); // sigue siendo LA MISMA sesión original
        Assert.Equal("[TEST] cuerpo editado", nota.Body); // la edición del contenido sí se aplicó
    }

    /// <summary>
    /// Design.md, Risk "pomodoroSessionId inválido en el create": un valor que ni siquiera tiene
    /// forma de Guid (no un id ajeno existente, sino texto no parseable) debe fallar el model
    /// binding de ASP.NET Core (CreateNoteDto.PomodoroSessionId es Guid?) y, con [ApiController],
    /// volver 400 automáticamente — nunca debe llegar a crear la nota.
    /// </summary>
    [Fact]
    public async Task Crear_Nota_Con_PomodoroSessionId_De_Formato_Invalido_Devuelve_400()
    {
        var (topicId, _) = await SeedTopicConSesionAsync();
        var cliente = _factory.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync("/api/notes", new
        {
            TopicId = topicId,
            Title = "[TEST] Nota con sesion malformada",
            Body = "[TEST] cuerpo",
            Metaphor = (string?)null,
            Difficulty = (int?)null,
            PomodoroSessionId = "no-es-un-guid"
        });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    /// <summary>
    /// Design.md, decisión "Borrado de la sesión → SET NULL": es el caso central de esa decisión y
    /// no tenía cobertura directa. Se borra la PomodoroSession referenciada por una nota ya creada y
    /// se confirma que la nota SOBREVIVE (no se borra en cascada) con su origen limpiado a null.
    /// </summary>
    [Fact]
    public async Task Borrar_La_Sesion_De_Pomodoro_Deja_La_Nota_Viva_Y_Sin_Asociacion()
    {
        var (topicId, sessionId) = await SeedTopicConSesionAsync();
        var cliente = _factory.CreateClient();

        var creacion = await cliente.PostAsJsonAsync("/api/notes", new
        {
            TopicId = topicId,
            Title = "[TEST] Nota con sesion que se va a borrar",
            Body = "[TEST] cuerpo",
            Metaphor = (string?)null,
            Difficulty = (int?)null,
            PomodoroSessionId = sessionId
        });
        Assert.Equal(HttpStatusCode.Created, creacion.StatusCode);
        var creada = await creacion.Content.ReadFromJsonAsync<JsonElementNote>();

        // Borrado DIRECTO de la sesión (no hay endpoint de borrado de PomodoroSession en la app;
        // se borra a nivel de BD, que es exactamente lo que ejercita la FK con SetNull).
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
            var sesion = await db.PomodoroSessions.SingleAsync(s => s.Id == sessionId);
            db.PomodoroSessions.Remove(sesion);
            await db.SaveChangesAsync();
        }

        using var scopeVerificacion = _factory.Services.CreateScope();
        var dbVerificacion = scopeVerificacion.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        var nota = await dbVerificacion.Notes.SingleAsync(n => n.Id == creada!.Id); // sigue viva
        Assert.Null(nota.PomodoroSessionId); // y su origen quedó en null (SET NULL, no cascada)
    }

    // Solo lo mínimo del DTO de respuesta que este test necesita leer (el Id para releer la BD).
    private sealed class JsonElementNote
    {
        public Guid Id { get; set; }
    }
}
