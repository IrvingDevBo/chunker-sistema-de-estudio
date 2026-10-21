using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Chunker.Domain.Entities;

namespace Chunker.Tests;

/// <summary>
/// Test de ENDPOINT del estado de exportación en la lista de notas (change add-vault-export, tarea 5.3).
/// <c>GET /api/topics/{id}/notes</c> debe traer, en CADA nota, su estado del vault para que la lista
/// y el hub lo pinten sin una llamada extra por nota:
/// <list type="bullet">
/// <item><c>vaultStatus</c>: "NuncaExportada" | "AlDia" | "ConCambios";</item>
/// <item><c>vaultExportedAt</c>: fecha del último envío (null si nunca se exportó).</item>
/// </list>
/// CONCEPTO: test de integración que recorre el flujo REAL (exportar, editar, listar), así que valida
/// la derivación del estado desde el hash persistido y no un dato sembrado a mano.
/// </summary>
public class VaultExportEstadoEnListaTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task GetNotesByTopic_Trae_El_Estado_De_Exportacion_De_Cada_Nota()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (temaId, nuncaId, alDiaId, conCambiosId) = await SembrarTemaConTresNotasAsync(fabrica);
        var cliente = fabrica.CreateClient();

        // Dos notas se exportan: una quedará al día y la otra cambiará después del envío.
        await cliente.PostAsync($"/api/notes/{alDiaId}/vault-export", null);
        await cliente.PostAsync($"/api/notes/{conCambiosId}/vault-export", null);
        var editada = await cliente.PutAsJsonAsync($"/api/notes/{conCambiosId}",
            new { title = "[TEST] Nota con cambios", body = "[TEST] cuerpo editado", metaphor = (string?)null, difficulty = (int?)null });
        Assert.Equal(HttpStatusCode.OK, editada.StatusCode);

        var respuesta = await cliente.GetAsync($"/api/topics/{temaId}/notes");

        respuesta.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var notas = json.RootElement.EnumerateArray().ToList();

        var nunca = Buscar(notas, nuncaId);
        Assert.Equal("NuncaExportada", nunca.GetProperty("vaultStatus").GetString());
        Assert.Equal(JsonValueKind.Null, nunca.GetProperty("vaultExportedAt").ValueKind);

        var alDia = Buscar(notas, alDiaId);
        Assert.Equal("AlDia", alDia.GetProperty("vaultStatus").GetString());
        Assert.Equal(JsonValueKind.String, alDia.GetProperty("vaultExportedAt").ValueKind);

        var conCambios = Buscar(notas, conCambiosId);
        Assert.Equal("ConCambios", conCambios.GetProperty("vaultStatus").GetString());
        // Con cambios pendientes sigue mostrándose la fecha del último envío.
        Assert.Equal(JsonValueKind.String, conCambios.GetProperty("vaultExportedAt").ValueKind);
    }

    // ------------------------------ siembra y ayudas ------------------------------

    private static JsonElement Buscar(List<JsonElement> notas, Guid id) =>
        notas.Single(n => n.GetProperty("id").GetGuid() == id);

    /// <summary>Un tema con tres notas [TEST] sin tarjetas (exportables). Devuelve sus ids.</summary>
    private static async Task<(Guid Tema, Guid Nunca, Guid AlDia, Guid ConCambios)> SembrarTemaConTresNotasAsync(
        ChunkerWebApplicationFactory fabrica)
    {
        var temaId = Guid.NewGuid();
        var nuncaId = Guid.NewGuid();
        var alDiaId = Guid.NewGuid();
        var conCambiosId = Guid.NewGuid();

        await fabrica.SeedAsync(db =>
        {
            var materiaId = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materiaId, Name = "[TEST] Materia estado", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = temaId, SubjectId = materiaId, Name = "[TEST] Tema estado", CreatedAt = Ahora });

            db.Notes.Add(NuevaNota(nuncaId, temaId, "[TEST] Nota nunca"));
            db.Notes.Add(NuevaNota(alDiaId, temaId, "[TEST] Nota al dia"));
            db.Notes.Add(NuevaNota(conCambiosId, temaId, "[TEST] Nota con cambios vieja"));
            return Task.CompletedTask;
        });

        return (temaId, nuncaId, alDiaId, conCambiosId);
    }

    private static Note NuevaNota(Guid id, Guid temaId, string titulo) => new()
    {
        Id = id,
        TopicId = temaId,
        Title = titulo,
        Body = "[TEST] cuerpo",
        CreatedAt = Ahora,
    };
}
