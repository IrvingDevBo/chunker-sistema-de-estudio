using System.Net;
using System.Text.Json;
using Chunker.Domain.Entities;

namespace Chunker.Tests;

/// <summary>
/// Test de ENDPOINT de <c>GET /api/videos</c> con filtro opcional <c>?subjectId=</c> (tarea 5.1, spec
/// subject-video-filter, requisito "Filtrar videos por materia"):
/// <list type="bullet">
/// <item>con <c>subjectId</c>: solo los videos asociados a notas de esa materia (nota → tema → materia);</item>
/// <item>sin query: todos los videos, como antes;</item>
/// <item>materia sin videos asociados: 200 con lista vacía, sin error.</item>
/// </list>
///
/// CONCEPTO: test de integración de endpoint (routing, [Authorize] reemplazado por la auth de prueba,
/// serialización JSON y SQLite temporal). Valida el CONTRATO HTTP que ve el frontend.
/// CONCEPTO: relación N:N <c>VideoReference ↔ Note</c> (skip navigation). Un video puede estar asociado
/// a notas de varias materias; el filtro debe mirar la materia de la NOTA, no la del video.
/// POR QUÉ una fábrica NUEVA por test: las aserciones de conjuntos exactos se romperían si otro test
/// dejara videos o notas que este vería.
/// </summary>
public class VideosEndpointTests
{
    private const string Ruta = "/api/videos";

    [Fact]
    public async Task GetVideos_Con_SubjectId_Devuelve_Solo_Los_Videos_De_Notas_De_Esa_Materia()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var ids = await SembrarAsync(fabrica);

        var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync($"{Ruta}?subjectId={ids.MateriaX}");

        respuesta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var videos = json.RootElement.EnumerateArray().Select(e => e.GetProperty("id").GetGuid()).ToList();

        // Solo el video de la nota de X. El de la nota de Y NO debe aparecer.
        var unico = Assert.Single(videos);
        Assert.Equal(ids.VideoDeNotaX, unico);
    }

    [Fact]
    public async Task GetVideos_Sin_SubjectId_Devuelve_Todos_Los_Videos()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var ids = await SembrarAsync(fabrica);

        var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync(Ruta);

        respuesta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var videos = json.RootElement.EnumerateArray().Select(e => e.GetProperty("id").GetGuid()).ToHashSet();

        // Sin filtro: los tres videos sembrados, incluido el que no tiene ninguna nota.
        Assert.Equal(
            new HashSet<Guid> { ids.VideoDeNotaX, ids.VideoDeNotaY, ids.VideoSinNota },
            videos);
    }

    [Fact]
    public async Task GetVideos_Con_Materia_Sin_Videos_Devuelve_200_Y_Lista_Vacia()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var ids = await SembrarAsync(fabrica);

        var cliente = fabrica.CreateClient();
        var respuesta = await cliente.GetAsync($"{Ruta}?subjectId={ids.MateriaZ}");

        // Materia Z tiene una nota pero ningún video asociado: lista vacía, no error.
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Array, json.RootElement.ValueKind);
        Assert.Equal(0, json.RootElement.GetArrayLength());
    }

    // ------------------------------ siembra ------------------------------

    /// <summary>Ids de la siembra, para que cada test afirme con valores exactos.</summary>
    private sealed record Siembra(
        Guid MateriaX,
        Guid MateriaY,
        Guid MateriaZ,
        Guid VideoDeNotaX,
        Guid VideoDeNotaY,
        Guid VideoSinNota);

    /// <summary>
    /// Materias X, Y y Z (cada una con su tema y nota). X tiene un video asociado a su nota; Y tiene
    /// otro video asociado a su nota; Z tiene una nota SIN video; y hay un video sin ninguna nota.
    /// </summary>
    private static async Task<Siembra> SembrarAsync(ChunkerWebApplicationFactory fabrica)
    {
        var ahora = DateTime.UtcNow;
        var materiaX = Guid.NewGuid();
        var materiaY = Guid.NewGuid();
        var materiaZ = Guid.NewGuid();
        var videoDeNotaX = Guid.NewGuid();
        var videoDeNotaY = Guid.NewGuid();
        var videoSinNota = Guid.NewGuid();

        await fabrica.SeedAsync(db =>
        {
            db.Subjects.Add(NuevaMateria(materiaX, "[TEST] Materia X", ahora));
            db.Subjects.Add(NuevaMateria(materiaY, "[TEST] Materia Y", ahora));
            db.Subjects.Add(NuevaMateria(materiaZ, "[TEST] Materia Z", ahora));

            var temaX = NuevoTema(materiaX, "[TEST] Tema X", ahora);
            var temaY = NuevoTema(materiaY, "[TEST] Tema Y", ahora);
            var temaZ = NuevoTema(materiaZ, "[TEST] Tema Z", ahora);
            db.Topics.Add(temaX);
            db.Topics.Add(temaY);
            db.Topics.Add(temaZ);

            // Nota de X con video: nota → tema → materia X.
            var notaX = NuevaNota(temaX.Id, "[TEST] Nota X", ahora);
            // Nota de Y con video: nota → tema → materia Y.
            var notaY = NuevaNota(temaY.Id, "[TEST] Nota Y", ahora);
            // Nota de Z SIN video: materia con notas pero sin videos asociados.
            var notaZ = NuevaNota(temaZ.Id, "[TEST] Nota Z", ahora);
            db.Notes.Add(notaX);
            db.Notes.Add(notaY);
            db.Notes.Add(notaZ);

            db.VideoReferences.Add(NuevoVideo(videoDeNotaX, "[TEST] Video de X", ahora, notaX));
            db.VideoReferences.Add(NuevoVideo(videoDeNotaY, "[TEST] Video de Y", ahora, notaY));
            db.VideoReferences.Add(NuevoVideo(videoSinNota, "[TEST] Video sin nota", ahora));
            return Task.CompletedTask;
        });

        return new Siembra(materiaX, materiaY, materiaZ, videoDeNotaX, videoDeNotaY, videoSinNota);
    }

    private static Subject NuevaMateria(Guid id, string nombre, DateTime ahora) => new()
    {
        Id = id,
        Name = nombre,
        Type = SubjectType.Study,
        CreatedAt = ahora,
    };

    private static Topic NuevoTema(Guid materiaId, string nombre, DateTime ahora) => new()
    {
        Id = Guid.NewGuid(),
        SubjectId = materiaId,
        Name = nombre,
        CreatedAt = ahora,
    };

    private static Note NuevaNota(Guid temaId, string titulo, DateTime ahora) => new()
    {
        Id = Guid.NewGuid(),
        TopicId = temaId,
        Title = titulo,
        Body = "[TEST] cuerpo",
        CreatedAt = ahora,
    };

    /// <summary>
    /// Video con su nota asociada (N:N). Si <paramref name="nota"/> es null, el video queda sin notas.
    /// </summary>
    private static VideoReference NuevoVideo(Guid id, string titulo, DateTime ahora, Note? nota = null)
    {
        var video = new VideoReference
        {
            Id = id,
            Url = "https://test.local/video",
            Title = titulo,
            CreatedAt = ahora,
        };
        if (nota is not null)
            video.Notes.Add(nota);
        return video;
    }
}
