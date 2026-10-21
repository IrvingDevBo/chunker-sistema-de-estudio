using System.Net;
using System.Reflection;
using System.Text.Json;
using Chunker.Api.Controllers;
using Chunker.Domain.Entities;

namespace Chunker.Tests;

/// <summary>
/// Test de ENDPOINT de <c>POST /api/notes/{id}/vault-export</c> (change add-vault-export, tarea 5.1).
/// Cubre el contrato HTTP que ve el frontend:
/// <list type="bullet">
/// <item>nota exportable y carpeta configurada: 200 con <c>resultado: "Escrito"</c> y un .md depositado;</item>
/// <item>reexportar sin cambios: 200 con <c>resultado: "SinCambios"</c> y no se reescribe;</item>
/// <item>alguna tarjeta sin aprobar (compuerta cerrada): 409 con mensaje en español;</item>
/// <item>carpeta de entrada no configurada o no escribible: 422 con mensaje que pide configurarla;</item>
/// <item>nota inexistente: 404 (lo traduce el middleware global, como en el resto de la API).</item>
/// </list>
///
/// CONCEPTO: test de integración de endpoint sobre un vault TEMPORAL (carpeta dentro de la carpeta
/// temporal de la fábrica). POR QUÉ: el puente escribe archivos reales; probarlo contra el vault de
/// Obsidian de Irving ensuciaría su Second Brain. La carpeta se borra al terminar la fábrica.
/// </summary>
public class VaultExportEndpointTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task PostVaultExport_Nota_Exportable_Con_Ruta_Deposita_El_Archivo_Y_Responde_Escrito()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var notaId = await SembrarNotaAsync(fabrica, aprobadas: [true]);

        var cliente = fabrica.CreateClient();
        var respuesta = await cliente.PostAsync($"/api/notes/{notaId}/vault-export", null);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal("Escrito", json.RootElement.GetProperty("resultado").GetString());

        // El artefacto llega a la carpeta de entrada con el sufijo de su clase (recalled-chunk).
        var depositados = Directory.GetFiles(fabrica.CarpetaVault, "*.md");
        var unico = Assert.Single(depositados);
        Assert.EndsWith("(source).md", unico);
    }

    [Fact]
    public async Task PostVaultExport_Reexportar_Sin_Cambios_Responde_SinCambios_Y_No_Duplica()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var notaId = await SembrarNotaAsync(fabrica, aprobadas: [true]);
        var cliente = fabrica.CreateClient();
        await cliente.PostAsync($"/api/notes/{notaId}/vault-export", null);

        var respuesta = await cliente.PostAsync($"/api/notes/{notaId}/vault-export", null);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal("SinCambios", json.RootElement.GetProperty("resultado").GetString());
        Assert.Single(Directory.GetFiles(fabrica.CarpetaVault, "*.md"));
    }

    [Fact]
    public async Task PostVaultExport_Con_Tarjeta_Sin_Aprobar_Responde_409_Y_No_Escribe()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var notaId = await SembrarNotaAsync(fabrica, aprobadas: [true, false]);

        var cliente = fabrica.CreateClient();
        var respuesta = await cliente.PostAsync($"/api/notes/{notaId}/vault-export", null);

        // Conflicto de estado: la nota existe, pero la compuerta de verificación está cerrada.
        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Contains("sin aprobar", json.RootElement.GetProperty("mensaje").GetString());
        Assert.Empty(Directory.GetFiles(fabrica.CarpetaVault, "*.md"));
    }

    [Fact]
    public async Task PostVaultExport_Sin_Carpeta_Configurada_Responde_422_Pidiendo_Configurarla()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var notaId = await SembrarNotaAsync(fabrica, aprobadas: [true]);
        // Quitar la carpeta de entrada simula "ruta no configurada o no escribible": IsConfigured da false.
        Directory.Delete(fabrica.CarpetaVault, recursive: true);

        var cliente = fabrica.CreateClient();
        var respuesta = await cliente.PostAsync($"/api/notes/{notaId}/vault-export", null);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Contains("carpeta de entrada del vault", json.RootElement.GetProperty("mensaje").GetString());
    }

    [Fact]
    public async Task PostVaultExport_Nota_Inexistente_Responde_404()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var cliente = fabrica.CreateClient();

        var respuesta = await cliente.PostAsync($"/api/notes/{Guid.NewGuid()}/vault-export", null);

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    [Fact]
    public void NotesController_No_Depende_De_Rachas_Estadisticas_Ni_Pomodoros()
    {
        // QUÉ: guarda estructural. Exportar NO debe contar como estudio (spec "Exportar no cuenta como
        // progreso de estudio"). Si alguien inyecta un servicio de métricas en el controlador, este test
        // lo detecta antes de que llegue a producción.
        // POR QUÉ por constructor: el endpoint solo puede llamar lo que recibe por DI; sin esas
        // dependencias es imposible que toque rachas, stats o pomodoros.
        var tiposProhibidos = new[] { "Metric", "Stats", "Pomodoro", "Study", "Streak", "Round" };

        var parametros = typeof(NotesController).GetConstructors()
            .SelectMany(c => c.GetParameters())
            .Select(p => p.ParameterType.Name)
            .ToList();

        foreach (var prohibido in tiposProhibidos)
            Assert.DoesNotContain(parametros, nombre => nombre.Contains(prohibido, StringComparison.OrdinalIgnoreCase));
    }

    // ------------------------------ siembra ------------------------------

    /// <summary>
    /// Siembra una materia, un tema y una nota [TEST] con una tarjeta por cada valor de
    /// <paramref name="aprobadas"/> (true = aprobada, false = en práctica). Sin tarjetas la nota es exportable.
    /// </summary>
    private static async Task<Guid> SembrarNotaAsync(ChunkerWebApplicationFactory fabrica, bool[] aprobadas)
    {
        var notaId = Guid.NewGuid();

        await fabrica.SeedAsync(db =>
        {
            var materiaId = Guid.NewGuid();
            var temaId = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materiaId, Name = "[TEST] Materia vault", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = temaId, SubjectId = materiaId, Name = "[TEST] Tema vault", CreatedAt = Ahora });

            var nota = new Note
            {
                Id = notaId,
                TopicId = temaId,
                Title = "[TEST] Nota vault",
                Body = "[TEST] cuerpo dictado de memoria",
                CreatedAt = Ahora,
            };
            foreach (var aprobada in aprobadas)
            {
                nota.Cards.Add(new Card
                {
                    Id = Guid.NewGuid(),
                    Question = "[TEST] ¿pregunta?",
                    Answer = "[TEST] respuesta",
                    CreatedAt = Ahora,
                    ApprovedAt = aprobada ? Ahora : null,
                });
            }
            db.Notes.Add(nota);
            return Task.CompletedTask;
        });

        return notaId;
    }
}
