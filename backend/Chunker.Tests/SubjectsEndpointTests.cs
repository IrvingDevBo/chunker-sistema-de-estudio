using System.Text.Json;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;

namespace Chunker.Tests;

/// <summary>
/// Test de ENDPOINT de <c>GET /api/subjects</c> (tarea 2.5): la respuesta HTTP real trae los
/// campos por materia del hub (<c>reviewsDue</c>, <c>nextReview</c>, <c>lastActivity</c>,
/// <c>reviewUrgency</c>) tanto para una materia CON actividad como para una SIN actividad.
///
/// CONCEPTO: test de integración (no de servicio). Recorre el pipeline completo: routing,
/// [Authorize] (reemplazado por la auth de prueba), serialización JSON camelCase y SQLite
/// temporal. Por eso valida el CONTRATO que ve el frontend, no solo el DTO en memoria.
/// Los datos se siembran con la fábrica compartida (ver ChunkerWebApplicationFactory).
/// </summary>
public class SubjectsEndpointTests : IClassFixture<ChunkerWebApplicationFactory>
{
    private readonly ChunkerWebApplicationFactory _factory;

    public SubjectsEndpointTests(ChunkerWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task GetSubjects_Incluye_Campos_Por_Materia_Con_Y_Sin_Actividad()
    {
        // Momento de referencia truncado al segundo: evita diferencias de precisión al ida y vuelta por SQLite/JSON.
        var now = DateTime.UtcNow;
        now = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
        var withActivityId = Guid.NewGuid();
        var withoutActivityId = Guid.NewGuid();
        var dueDate = now.AddDays(-5);
        var lastStart = now.AddHours(-1);

        await _factory.SeedAsync(db =>
        {
            // Materia CON actividad: una tarjeta vencida hace 5 días (intervalo 10 → atraso del 50%,
            // por encima del umbral de 30% → "vencido") y un pomodoro iniciado hace 1 hora.
            var withActivity = NewSubject(withActivityId, "[TEST] Materia con actividad", now);
            var topic = NewTopic(withActivity.Id, "[TEST] Tema con actividad", now);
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
                ApprovedAt = now, // material de repaso: aprobado (change separar-practica-y-repaso-espaciado)
            };
            db.Subjects.Add(withActivity);
            db.Topics.Add(topic);
            db.Notes.Add(note);
            db.Cards.Add(card);
            db.ReviewSchedules.Add(new ReviewSchedule
            {
                Id = Guid.NewGuid(),
                CardId = card.Id,
                Interval = 10,
                NextReview = dueDate,
            });
            db.PomodoroSessions.Add(new PomodoroSession
            {
                Id = Guid.NewGuid(),
                SubjectId = withActivity.Id,
                TopicId = topic.Id,
                StartedAt = lastStart,
                CompletedAt = null,
            });

            // Materia SIN actividad: sin tarjetas ni pomodoros.
            db.Subjects.Add(NewSubject(withoutActivityId, "[TEST] Materia sin actividad", now));
            return Task.CompletedTask;
        });

        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/subjects");

        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = json.RootElement.EnumerateArray().ToList();

        // Materia con actividad: campos con valores reales.
        var withActivity = items.Single(e => e.GetProperty("id").GetGuid() == withActivityId);
        Assert.Equal(1, withActivity.GetProperty("reviewsDue").GetInt32());
        Assert.Equal(dueDate, withActivity.GetProperty("nextReview").GetDateTime());
        Assert.Equal(lastStart, withActivity.GetProperty("lastActivity").GetDateTime());
        Assert.Equal("vencido", withActivity.GetProperty("reviewUrgency").GetString());

        // Materia sin actividad: 0 / null / "aTiempo". Los campos existen aunque sean null.
        var withoutActivity = items.Single(e => e.GetProperty("id").GetGuid() == withoutActivityId);
        Assert.Equal(0, withoutActivity.GetProperty("reviewsDue").GetInt32());
        Assert.Equal(JsonValueKind.Null, withoutActivity.GetProperty("nextReview").ValueKind);
        Assert.Equal(JsonValueKind.Null, withoutActivity.GetProperty("lastActivity").ValueKind);
        Assert.Equal("aTiempo", withoutActivity.GetProperty("reviewUrgency").GetString());
    }

    // ------------------------------ ayudas ------------------------------

    private static Subject NewSubject(Guid id, string name, DateTime now) => new()
    {
        Id = id,
        Name = name,
        Type = SubjectType.Study,
        CreatedAt = now,
    };

    private static Topic NewTopic(Guid subjectId, string name, DateTime now) => new()
    {
        Id = Guid.NewGuid(),
        SubjectId = subjectId,
        Name = name,
        CreatedAt = now,
    };
}
