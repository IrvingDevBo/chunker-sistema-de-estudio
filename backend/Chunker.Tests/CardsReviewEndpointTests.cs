using System.Text.Json;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;

namespace Chunker.Tests;

/// <summary>
/// Test de ENDPOINT del filtro de materias (tarea 3.4, spec scoped-review, D4):
/// <c>GET /api/reviews/due?subjects=A,B</c> y <c>GET /api/reviews/due-count?subjects=A,B</c>.
///
/// CONCEPTO: test de integración. Recorre routing, binding del query param, el
/// servicio y SQLite temporal, y valida el CONTRATO HTTP que ve el frontend.
/// Por qué una fábrica NUEVA por test: la fábrica compartida de la clase guardaría
/// las tarjetas de un test en los siguientes y rompería los conteos exactos. Cada
/// test siembra su propia base temporal descartable.
///
/// Por qué valores exactos: "devuelve algo" no prueba el filtro; hay que comprobar
/// qué tarjetas (por id) y cuántas llegan.
/// </summary>
public class CardsReviewEndpointTests
{
    [Fact]
    public async Task Due_Con_Subjects_Devuelve_Solo_Vencidas_De_Las_Materias_Pedidas()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var datos = await SembrarMateriasAsync(fabrica);

        var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync($"/api/reviews/due?subjects={datos.A},{datos.B}");

        respuesta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var idsDevueltos = json.RootElement.EnumerateArray()
            .Select(e => e.GetProperty("cardId").GetGuid())
            .ToHashSet();

        // A tiene 2 vencidas, B tiene 1 vencida. C (no pedida) y la tarjeta futura de A quedan afuera.
        Assert.Equal(3, idsDevueltos.Count);
        Assert.Equal(new HashSet<Guid> { datos.TarjetaA1, datos.TarjetaA2, datos.TarjetaB1 }, idsDevueltos);
    }

    [Fact]
    public async Task DueCount_Con_Subjects_Cuenta_Solo_Vencidas_De_Las_Materias_Pedidas()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var datos = await SembrarMateriasAsync(fabrica);

        var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync($"/api/reviews/due-count?subjects={datos.A},{datos.B}");

        respuesta.EnsureSuccessStatusCode();
        // Se verifica que el conteo respeta el filtro: 2 vencidas de A + 1 de B = 3.
        // Si el filtro se ignorara, daría 4 (todas las vencidas del seed: A1, A2, B1, C1),
        // así que el 3 exacto prueba que la vencida de C (materia no pedida) queda afuera.
        Assert.Equal(3, int.Parse(await respuesta.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task Due_Con_Subjects_Sin_Ids_Validos_Devuelve_Cola_Vacia_Y_Conteo_Cero()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarMateriasAsync(fabrica); // hay 4 vencidas en la base: el filtro roto las devolvería todas

        var cliente = fabrica.CreateClient();
        // "basura" no es Guid: el parseo tolerante no deja ningún id. Como `subjects` se envió,
        // el filtro debe quedar VACÍO (no "sin filtro"): ninguna tarjeta de ninguna materia.
        var respuesta = await cliente.GetAsync("/api/reviews/due?subjects=basura");

        respuesta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(0, json.RootElement.GetArrayLength());

        var conteo = await cliente.GetAsync("/api/reviews/due-count?subjects=basura");
        conteo.EnsureSuccessStatusCode();
        Assert.Equal(0, int.Parse(await conteo.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task Due_Sin_Subjects_Devuelve_Todas_Las_Vencidas_Como_Hoy()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var datos = await SembrarMateriasAsync(fabrica);

        var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync("/api/reviews/due");

        respuesta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var idsDevueltos = json.RootElement.EnumerateArray()
            .Select(e => e.GetProperty("cardId").GetGuid())
            .ToHashSet();

        // Sin query: las 4 vencidas de A, B y C (la futura de A no aparece). Igual que antes del filtro.
        Assert.Equal(4, idsDevueltos.Count);
        Assert.Equal(
            new HashSet<Guid> { datos.TarjetaA1, datos.TarjetaA2, datos.TarjetaB1, datos.TarjetaC1 },
            idsDevueltos);

        var conteo = await cliente.GetAsync("/api/reviews/due-count");
        conteo.EnsureSuccessStatusCode();
        Assert.Equal(4, int.Parse(await conteo.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task Due_Con_Una_Materia_Sin_Vencidas_En_El_Filtro_No_Rompe()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var datos = await SembrarMateriasAsync(fabrica);

        var cliente = fabrica.CreateClient();
        // D no tiene ninguna tarjeta: el filtro debe devolver solo las de A, sin error.
        var respuesta = await cliente.GetAsync($"/api/reviews/due?subjects={datos.A},{datos.D}");

        respuesta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var idsDevueltos = json.RootElement.EnumerateArray()
            .Select(e => e.GetProperty("cardId").GetGuid())
            .ToHashSet();
        Assert.Equal(new HashSet<Guid> { datos.TarjetaA1, datos.TarjetaA2 }, idsDevueltos);

        var conteo = await cliente.GetAsync($"/api/reviews/due-count?subjects={datos.A},{datos.D}");
        conteo.EnsureSuccessStatusCode();
        Assert.Equal(2, int.Parse(await conteo.Content.ReadAsStringAsync()));
    }

    // ------------------------------ ayudas ------------------------------

    private sealed record DatosSembrados(
        Guid A, Guid B, Guid C, Guid D,
        Guid TarjetaA1, Guid TarjetaA2, Guid TarjetaB1, Guid TarjetaC1);

    /// <summary>
    /// Materias A, B, C y D (D sin tarjetas). A: 2 vencidas + 1 futura. B: 1 vencida.
    /// C: 1 vencida (no pedida en los filtros). Todas las vencidas son de ayer.
    /// </summary>
    private static async Task<DatosSembrados> SembrarMateriasAsync(ChunkerWebApplicationFactory fabrica)
    {
        // Momento de referencia truncado al segundo: evita diferencias de precisión al ida y vuelta por SQLite/JSON.
        var now = DateTime.UtcNow;
        now = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
        var vencida = now.AddDays(-1);
        var futura = now.AddDays(7);

        var datos = new DatosSembrados(
            A: Guid.NewGuid(), B: Guid.NewGuid(), C: Guid.NewGuid(), D: Guid.NewGuid(),
            TarjetaA1: Guid.NewGuid(), TarjetaA2: Guid.NewGuid(), TarjetaB1: Guid.NewGuid(), TarjetaC1: Guid.NewGuid());

        await fabrica.SeedAsync(db =>
        {
            db.Subjects.Add(NewSubject(datos.A, "[TEST] Materia A", now));
            db.Subjects.Add(NewSubject(datos.B, "[TEST] Materia B", now));
            db.Subjects.Add(NewSubject(datos.C, "[TEST] Materia C", now));
            db.Subjects.Add(NewSubject(datos.D, "[TEST] Materia D", now));

            AgregarTarjeta(db, datos.A, datos.TarjetaA1, vencida, now);
            AgregarTarjeta(db, datos.A, datos.TarjetaA2, vencida, now);
            AgregarTarjeta(db, datos.A, Guid.NewGuid(), futura, now); // no vencida: nunca debe aparecer
            AgregarTarjeta(db, datos.B, datos.TarjetaB1, vencida, now);
            AgregarTarjeta(db, datos.C, datos.TarjetaC1, vencida, now);
            return Task.CompletedTask;
        });

        return datos;
    }

    /// <summary>Tarjeta con su agenda: Materia → Tema → Nota → Tarjeta → ReviewSchedule.</summary>
    private static void AgregarTarjeta(ChunkerDbContext db, Guid subjectId, Guid cardId, DateTime nextReview, DateTime now)
    {
        var topic = new Topic
        {
            Id = Guid.NewGuid(),
            SubjectId = subjectId,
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
            Id = cardId,
            NoteId = note.Id,
            Question = "[TEST] pregunta",
            Answer = "[TEST] respuesta",
            CreatedAt = now,
            ApprovedAt = now, // material de repaso: aprobado (change separar-practica-y-repaso-espaciado)
        };
        db.Topics.Add(topic);
        db.Notes.Add(note);
        db.Cards.Add(card);
        db.ReviewSchedules.Add(new ReviewSchedule
        {
            Id = Guid.NewGuid(),
            CardId = cardId,
            Interval = 10,
            NextReview = nextReview,
        });
    }

    private static Subject NewSubject(Guid id, string name, DateTime now) => new()
    {
        Id = id,
        Name = name,
        Type = SubjectType.Study,
        CreatedAt = now,
    };
}
