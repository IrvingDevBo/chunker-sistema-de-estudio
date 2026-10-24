using System.Net;
using System.Text.Json;
using Chunker.Domain.Entities;

namespace Chunker.Tests;

/// <summary>
/// Test de ENDPOINT de <c>GET /api/subjects/{id}/notes</c> (change polish-ui-and-ux, tarea 5.1, design D6).
/// QUÉ: la Biblioteca necesita las notas de TODOS los temas de una materia, cada una con el nombre de su tema.
/// POR QUÉ un endpoint y no N llamadas: sin él el cliente haría una petición por tema para pintar una sola lista.
/// NOTA de autorización: el modelo de datos de Chunker no tiene dueño por materia (no hay UserId en Subject),
/// así que "materia ajena" no existe como caso; el único 404 posible es el de una materia inexistente.
/// </summary>
public class SubjectNotesEndpointTests
{
    [Fact]
    public async Task GetSubjectNotes_Devuelve_Notas_De_Todos_Los_Temas_Con_El_Nombre_Del_Tema()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var ahora = DateTime.UtcNow;
        var materiaId = Guid.NewGuid();
        var otraMateriaId = Guid.NewGuid();
        var notaAId = Guid.NewGuid();
        var notaBId = Guid.NewGuid();
        var notaAjenaId = Guid.NewGuid();

        await fabrica.SeedAsync(db =>
        {
            var temaA = Tema(materiaId, "[TEST] Tema A", ahora);
            var temaB = Tema(materiaId, "[TEST] Tema B", ahora);
            var temaAjeno = Tema(otraMateriaId, "[TEST] Tema ajeno", ahora);
            db.Subjects.Add(Materia(materiaId, "[TEST] Materia", ahora));
            db.Subjects.Add(Materia(otraMateriaId, "[TEST] Otra materia", ahora));
            db.Topics.AddRange(temaA, temaB, temaAjeno);
            db.Notes.AddRange(
                Nota(notaAId, temaA.Id, "[TEST] Nota A", ahora),
                Nota(notaBId, temaB.Id, "[TEST] Nota B", ahora),
                Nota(notaAjenaId, temaAjeno.Id, "[TEST] Nota de otra materia", ahora));
            return Task.CompletedTask;
        });

        var respuesta = await fabrica.CreateClient().GetAsync($"/api/subjects/{materiaId}/notes");

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var notas = json.RootElement.EnumerateArray().ToList();

        // Solo las dos notas de la materia pedida, no la de la otra.
        Assert.Equal(2, notas.Count);
        Assert.Equal("[TEST] Tema A", notas.Single(n => n.GetProperty("id").GetGuid() == notaAId).GetProperty("topicName").GetString());
        Assert.Equal("[TEST] Tema B", notas.Single(n => n.GetProperty("id").GetGuid() == notaBId).GetProperty("topicName").GetString());
        Assert.DoesNotContain(notas, n => n.GetProperty("id").GetGuid() == notaAjenaId);
    }

    [Fact]
    public async Task GetSubjectNotes_Con_Materia_Inexistente_Devuelve_404()
    {
        using var fabrica = new ChunkerWebApplicationFactory();

        var respuesta = await fabrica.CreateClient().GetAsync($"/api/subjects/{Guid.NewGuid()}/notes");

        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
    }

    private static Subject Materia(Guid id, string nombre, DateTime ahora) =>
        new() { Id = id, Name = nombre, Type = SubjectType.Study, CreatedAt = ahora };

    private static Topic Tema(Guid materiaId, string nombre, DateTime ahora) =>
        new() { Id = Guid.NewGuid(), SubjectId = materiaId, Name = nombre, CreatedAt = ahora };

    private static Note Nota(Guid id, Guid temaId, string titulo, DateTime ahora) =>
        new() { Id = id, TopicId = temaId, Title = titulo, Body = "[TEST] cuerpo", CreatedAt = ahora };
}
