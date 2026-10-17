using System.Net;
using System.Text.Json;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;

namespace Chunker.Tests;

/// <summary>
/// Pasada de refuerzo del tester (modo B) sobre el parámetro <c>subjects</c> de
/// <c>GET /api/reviews/due</c> y <c>GET /api/reviews/due-count</c>: casos borde del parseo y del
/// default (sin parámetro = camino previo). Endpoint real sobre SQLite temporal, datos [TEST].
///
/// Criterio que se fija: <c>subjects</c> ausente o vacío/espacios = sin filtro (lista de ids nula o
/// vacía para el servicio); <c>subjects</c> con texto y ningún Guid válido = fail-closed (vacío).
/// </summary>
public class CardsReviewSubjectsEdgeTests
{
    private const string RutaCola = "/api/reviews/due";
    private const string RutaConteo = "/api/reviews/due-count";

    [Fact]
    public async Task Sin_Parametro_Devuelve_Todas_Las_Vencidas_De_Todas_Las_Materias()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var datos = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var cola = await PedirColaAsync(cliente, RutaCola);
        var conteo = await PedirConteoAsync(cliente, RutaConteo);

        Assert.Equal(new HashSet<Guid> { datos.A1, datos.A2, datos.B1, datos.C1 }, cola.ToHashSet());
        Assert.Equal(4, conteo);
        Assert.Equal(cola.Count, conteo);
    }

    [Fact]
    public async Task Subjects_Vacio_Equivale_A_Sin_Filtro()
    {
        // "subjects=" (sin texto) no debe interpretarse como "ninguna materia": es "sin filtro".
        using var fabrica = new ChunkerWebApplicationFactory();
        var datos = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var cola = await PedirColaAsync(cliente, $"{RutaCola}?subjects=");
        var conteo = await PedirConteoAsync(cliente, $"{RutaConteo}?subjects=");

        Assert.Equal(new HashSet<Guid> { datos.A1, datos.A2, datos.B1, datos.C1 }, cola.ToHashSet());
        Assert.Equal(4, conteo);
    }

    [Fact]
    public async Task Subjects_Solo_Espacios_Equivale_A_Sin_Filtro()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var conteo = await PedirConteoAsync(cliente, $"{RutaConteo}?subjects=%20%20");

        Assert.Equal(4, conteo);
    }

    [Fact]
    public async Task Subjects_Solo_Comas_Es_Fail_Closed_Y_Devuelve_Vacio()
    {
        // Hay texto pero ningún id válido: NO se ensancha a "todas". Fija el criterio fail-closed.
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var cola = await PedirColaAsync(cliente, $"{RutaCola}?subjects=,,");
        var conteo = await PedirConteoAsync(cliente, $"{RutaConteo}?subjects=,,");

        Assert.Empty(cola);
        Assert.Equal(0, conteo);
    }

    [Fact]
    public async Task Id_Valido_Mezclado_Con_Basura_Filtra_Solo_Por_El_Valido()
    {
        // Los ids que no son Guid se ignoran (no 400); el válido sigue filtrando.
        using var fabrica = new ChunkerWebApplicationFactory();
        var datos = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var cola = await PedirColaAsync(cliente, $"{RutaCola}?subjects=basura,{datos.B},xyz");
        var conteo = await PedirConteoAsync(cliente, $"{RutaConteo}?subjects=basura,{datos.B},xyz");

        Assert.Equal(new HashSet<Guid> { datos.B1 }, cola.ToHashSet());
        Assert.Equal(1, conteo);
    }

    [Fact]
    public async Task Guid_En_Mayusculas_Tambien_Filtra()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var datos = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var conteo = await PedirConteoAsync(cliente, $"{RutaConteo}?subjects={datos.C.ToString().ToUpperInvariant()}");

        Assert.Equal(1, conteo); // solo C1 vencida de C (C2 está agendada a futuro)
    }

    [Fact]
    public async Task Materia_Inexistente_Devuelve_Cola_Vacia_Y_Conteo_Cero_Sin_Error()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();
        var inexistente = Guid.NewGuid();

        var respuestaCola = await cliente.GetAsync($"{RutaCola}?subjects={inexistente}");
        var respuestaConteo = await cliente.GetAsync($"{RutaConteo}?subjects={inexistente}");

        Assert.Equal(HttpStatusCode.OK, respuestaCola.StatusCode);
        Assert.Equal(HttpStatusCode.OK, respuestaConteo.StatusCode);
        Assert.Empty(await PedirColaAsync(cliente, $"{RutaCola}?subjects={inexistente}"));
        Assert.Equal(0, await PedirConteoAsync(cliente, $"{RutaConteo}?subjects={inexistente}"));
    }

    // ------------------------------ ayudas ------------------------------

    private static async Task<List<Guid>> PedirColaAsync(HttpClient cliente, string ruta)
    {
        var respuesta = await cliente.GetAsync(ruta);
        respuesta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        return json.RootElement.EnumerateArray()
            .Select(e => e.GetProperty("cardId").GetGuid())
            .ToList();
    }

    private static async Task<int> PedirConteoAsync(HttpClient cliente, string ruta)
    {
        var respuesta = await cliente.GetAsync(ruta);
        respuesta.EnsureSuccessStatusCode();
        return int.Parse(await respuesta.Content.ReadAsStringAsync());
    }

    private sealed record Datos(Guid A, Guid B, Guid C, Guid A1, Guid A2, Guid B1, Guid C1);

    /// <summary>
    /// A tiene 2 vencidas (A1, A2) y 1 futura (A3, no cuenta); B tiene 1 vencida (B1); C tiene 1
    /// vencida (C1) y 1 futura (C2). Total vencidas sin filtro: 4.
    /// </summary>
    private static async Task<Datos> SembrarAsync(ChunkerWebApplicationFactory fabrica)
    {
        var now = DateTime.UtcNow;
        now = new DateTime(now.Ticks - now.Ticks % TimeSpan.TicksPerSecond, DateTimeKind.Utc);
        var vencida = now.AddDays(-1);
        var futura = now.AddDays(3);

        var datos = new Datos(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        await fabrica.SeedAsync(db =>
        {
            db.Subjects.Add(Materia(datos.A, "[TEST] Materia A", now));
            db.Subjects.Add(Materia(datos.B, "[TEST] Materia B", now));
            db.Subjects.Add(Materia(datos.C, "[TEST] Materia C", now));

            AgregarTarjeta(db, datos.A, datos.A1, vencida, now);
            AgregarTarjeta(db, datos.A, datos.A2, vencida, now);
            AgregarTarjeta(db, datos.A, Guid.NewGuid(), futura, now);
            AgregarTarjeta(db, datos.B, datos.B1, vencida, now);
            AgregarTarjeta(db, datos.C, datos.C1, vencida, now);
            AgregarTarjeta(db, datos.C, Guid.NewGuid(), futura, now);
            return Task.CompletedTask;
        });

        return datos;
    }

    private static Subject Materia(Guid id, string nombre, DateTime now) => new()
    {
        Id = id,
        Name = nombre,
        Type = SubjectType.Study,
        CreatedAt = now,
    };

    private static void AgregarTarjeta(ChunkerDbContext db, Guid subjectId, Guid cardId, DateTime nextReview, DateTime now)
    {
        var tema = new Topic { Id = Guid.NewGuid(), SubjectId = subjectId, Name = "[TEST] Tema", CreatedAt = now };
        var nota = new Note { Id = Guid.NewGuid(), TopicId = tema.Id, Title = "[TEST] Nota", Body = "[TEST] cuerpo", CreatedAt = now };
        var tarjeta = new Card { Id = cardId, NoteId = nota.Id, Question = "[TEST] pregunta", Answer = "[TEST] respuesta", CreatedAt = now, ApprovedAt = now };
        db.Topics.Add(tema);
        db.Notes.Add(nota);
        db.Cards.Add(tarjeta);
        db.ReviewSchedules.Add(new ReviewSchedule { Id = Guid.NewGuid(), CardId = cardId, Interval = 10, NextReview = nextReview });
    }
}
