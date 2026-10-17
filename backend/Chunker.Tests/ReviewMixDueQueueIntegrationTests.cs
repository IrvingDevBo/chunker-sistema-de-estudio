using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;

namespace Chunker.Tests;

/// <summary>
/// Test de INTEGRACIÓN del flujo completo de mezclas (tarea 4.5, spec scoped-review, "Guardar una mezcla",
/// design D4/D5): usar una mezcla guardada como filtro de <c>GET /api/reviews/due</c> da la misma cola
/// que pasar a mano los mismos <c>subjects</c>.
///
/// CONCEPTO: test de integración de punta a punta por HTTP. Recorre el POST de la mezcla, el GET del
/// listado, el filtro de la cola y el conteo, sobre SQLite temporal. Valida el contrato que ve el frontend:
/// la mezcla es solo una forma guardada de elegir materias, NO otro camino de cálculo.
///
/// CRITERIO EXPLÍCITO de "usar la mezcla": se leen los <c>subjectIds</c> de la mezcla desde
/// <c>GET /api/review-mixes</c> y se pasan tal cual a <c>reviews/due</c>. Así el test no depende de cómo
/// la mezcla guarda internamente sus materias: solo de lo que el frontend recibe.
///
/// POR QUÉ comparar CONJUNTOS de ids de tarjeta (no listas ordenadas): la cola está barajada entre
/// materias a propósito, así que el orden cambia entre llamadas. Lo que importa es QUÉ tarjetas entran.
/// POR QUÉ una fábrica NUEVA por test: los conteos exactos se romperían si quedaran mezclas o tarjetas de
/// otro test.
/// </summary>
public class ReviewMixDueQueueIntegrationTests
{
    private const string RutaMezclas = "/api/review-mixes";
    private const string RutaCola = "/api/reviews/due";
    private const string RutaConteo = "/api/reviews/due-count";

    [Fact]
    public async Task Usar_Una_Mezcla_Como_Filtro_Da_La_Misma_Cola_Que_Pasar_Sus_Materias_A_Mano()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var datos = await SembrarMateriasConVencidasAsync(fabrica);
        var cliente = fabrica.CreateClient();

        // 1) Guardar la mezcla con A y B (no C).
        var creada = await cliente.PostAsJsonAsync(RutaMezclas, new
        {
            name = "[TEST] Mezcla A+B",
            subjectIds = new[] { datos.A, datos.B },
        });
        Assert.Equal(HttpStatusCode.Created, creada.StatusCode);

        // 2) Criterio explícito de "usar la mezcla": leer sus subjectIds del listado y pasarlos a la cola.
        var idsMezcla = await LeerSubjectIdsDeLaMezclaAsync(cliente, "[TEST] Mezcla A+B");
        var colaDesdeMezcla = await PedirColaAsync(cliente, idsMezcla);

        // 3) Pasar las mismas materias "a mano" (ids sembrados, sin pasar por la mezcla).
        var colaAMano = await PedirColaAsync(cliente, new[] { datos.A, datos.B });

        // Guarda contra falso verde: la cola debe tener tarjetas (si no, dos colas vacías "coinciden").
        Assert.NotEmpty(colaAMano);
        Assert.Equal(
            new HashSet<Guid> { datos.A1, datos.A2, datos.B1 },
            colaAMano.ToHashSet());

        // Mezcla y "a mano" dan el mismo CONJUNTO de tarjetas (el orden queda fuera a propósito).
        Assert.Equal(colaAMano.ToHashSet(), colaDesdeMezcla.ToHashSet());
        Assert.Equal(colaAMano.Count, colaDesdeMezcla.Count);

        // Ninguna tarjeta de C (materia no incluida en la mezcla).
        Assert.DoesNotContain(datos.C1, colaDesdeMezcla);
        Assert.DoesNotContain(datos.C2, colaDesdeMezcla);
    }

    [Fact]
    public async Task El_Conteo_De_Due_Count_Con_Los_Ids_De_La_Mezcla_Coincide_Con_El_Tamano_De_La_Cola()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var datos = await SembrarMateriasConVencidasAsync(fabrica);
        var cliente = fabrica.CreateClient();

        await cliente.PostAsJsonAsync(RutaMezclas, new
        {
            name = "[TEST] Mezcla A+B",
            subjectIds = new[] { datos.A, datos.B },
        });
        var idsMezcla = await LeerSubjectIdsDeLaMezclaAsync(cliente, "[TEST] Mezcla A+B");

        var cola = await PedirColaAsync(cliente, idsMezcla);
        var conteo = await cliente.GetAsync($"{RutaConteo}?subjects={Unir(idsMezcla)}");
        conteo.EnsureSuccessStatusCode();
        var numero = int.Parse(await conteo.Content.ReadAsStringAsync());

        // El badge del tablero (due-count) debe marcar exactamente lo que muestra la cola (3 = A1, A2, B1).
        Assert.Equal(3, numero);
        Assert.Equal(cola.Count, numero);
    }

    // ------------------------------ ayudas ------------------------------

    /// <summary>
    /// Pide la cola filtrada por las materias dadas y devuelve los cardId (en el orden que llega).
    /// </summary>
    private static async Task<List<Guid>> PedirColaAsync(HttpClient cliente, IEnumerable<Guid> subjectIds)
    {
        var respuesta = await cliente.GetAsync($"{RutaCola}?subjects={Unir(subjectIds)}");
        respuesta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        return json.RootElement.EnumerateArray()
            .Select(e => e.GetProperty("cardId").GetGuid())
            .ToList();
    }

    /// <summary>
    /// Lee del listado la mezcla con ese nombre y devuelve sus subjectIds. Falla si no existe.
    /// </summary>
    private static async Task<List<Guid>> LeerSubjectIdsDeLaMezclaAsync(HttpClient cliente, string nombre)
    {
        var respuesta = await cliente.GetAsync(RutaMezclas);
        respuesta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var mezcla = json.RootElement.EnumerateArray()
            .Single(m => m.GetProperty("name").GetString() == nombre);
        return mezcla.GetProperty("subjectIds").EnumerateArray().Select(e => e.GetGuid()).ToList();
    }

    private static string Unir(IEnumerable<Guid> ids) => string.Join(",", ids);

    private sealed record DatosSembrados(
        Guid A, Guid B, Guid C,
        Guid A1, Guid A2, Guid B1, Guid C1, Guid C2);

    /// <summary>
    /// Materias A, B y C, todas con tarjetas vencidas: A tiene 2 (A1, A2), B tiene 1 (B1) y C tiene 2 (C1, C2).
    /// Así la mezcla A+B debe excluir C y el conteo esperado es 3, no 5.
    /// </summary>
    private static async Task<DatosSembrados> SembrarMateriasConVencidasAsync(ChunkerWebApplicationFactory fabrica)
    {
        // Momento de referencia truncado al segundo: evita diferencias de precisión al ida y vuelta por SQLite/JSON.
        var now = DateTime.UtcNow;
        now = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
        var vencida = now.AddDays(-1);

        var datos = new DatosSembrados(
            A: Guid.NewGuid(), B: Guid.NewGuid(), C: Guid.NewGuid(),
            A1: Guid.NewGuid(), A2: Guid.NewGuid(), B1: Guid.NewGuid(), C1: Guid.NewGuid(), C2: Guid.NewGuid());

        await fabrica.SeedAsync(db =>
        {
            db.Subjects.Add(NewSubject(datos.A, "[TEST] Materia A", now));
            db.Subjects.Add(NewSubject(datos.B, "[TEST] Materia B", now));
            db.Subjects.Add(NewSubject(datos.C, "[TEST] Materia C", now));

            AgregarTarjeta(db, datos.A, datos.A1, vencida, now);
            AgregarTarjeta(db, datos.A, datos.A2, vencida, now);
            AgregarTarjeta(db, datos.B, datos.B1, vencida, now);
            AgregarTarjeta(db, datos.C, datos.C1, vencida, now);
            AgregarTarjeta(db, datos.C, datos.C2, vencida, now);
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
            // La cola de repaso solo trae tarjetas APROBADAS (change
            // separar-practica-y-repaso-espaciado): el material de repaso nace aprobado.
            ApprovedAt = now,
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
