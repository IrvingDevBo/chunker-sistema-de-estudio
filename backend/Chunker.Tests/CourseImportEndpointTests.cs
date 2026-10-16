using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Chunker.Tests;

/// <summary>
/// Test de ENDPOINT de <c>POST /api/import/course</c> (tarea 4.1 de
/// carga-en-bloque-de-curso): la vía de CARGA EN BLOQUE de un curso estudiado
/// offline, SEPARADA del round-trip <c>/import/markdown</c> (crear jerarquía vs.
/// reconciliar notas por GUID, design D4).
///
/// CONCEPTO: test de integración (no de servicio). Recorre el pipeline completo:
/// routing, [Authorize] (reemplazado por la auth de prueba), binding del body JSON,
/// el servicio de carga y SQLite temporal. Valida el CONTRATO HTTP que ve el
/// frontend (cuerpo camelCase), no solo el DTO en memoria.
///
/// POR QUÉ el rechazo responde 200 (no 400): el archivo inválido es un RESULTADO DE
/// NEGOCIO (design D4/spec) que se reporta DENTRO del resumen (rejectionReason), para
/// que la UI muestre el motivo con el mismo control que un alta exitosa. No es un
/// error de protocolo HTTP.
/// </summary>
public class CourseImportEndpointTests : IClassFixture<ChunkerWebApplicationFactory>
{
    private const string Ruta = "/api/import/course";
    private readonly ChunkerWebApplicationFactory _factory;

    public CourseImportEndpointTests(ChunkerWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Post_Md_Valido_Devuelve_200_Con_El_Resumen_Y_Conteos()
    {
        // fecha-estudio = AYER: el backdating (fecha-estudio + 1 día) deja el primer
        // repaso HOY, así el efecto es visible. Se calcula relativo para no depender
        // de una fecha fija (el parser rechaza fechas futuras).
        var ayer = DateTime.UtcNow.Date.AddDays(-1).ToString("yyyy-MM-dd");
        var md =
            "---\n" +
            "materia: [TEST] Curso Endpoint\n" +
            "tipo: Estudio\n" +
            $"fecha-estudio: {ayer}\n" +
            "---\n" +
            "## Tema: Tema Uno\n" +
            "### Nota: Primera nota\n" +
            "Cuerpo de la primera nota.\n" +
            "#flashcards\n" +
            "¿Pregunta uno? :: Respuesta uno\n" +
            "¿Pregunta dos? :: Respuesta dos\n" +
            "### Nota: Segunda nota\n" +
            "Cuerpo de la segunda nota.\n";

        var cliente = _factory.CreateClient();
        var respuesta = await cliente.PostAsJsonAsync(Ruta, new { content = md });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var raiz = json.RootElement;

        // Contrato camelCase que ve el frontend.
        Assert.Equal("[TEST] Curso Endpoint", raiz.GetProperty("subjectName").GetString());
        Assert.False(raiz.GetProperty("subjectReused").GetBoolean()); // materia nueva
        Assert.Equal(1, raiz.GetProperty("topicsCreated").GetInt32());
        Assert.Equal(2, raiz.GetProperty("notesCreated").GetInt32());
        Assert.Equal(2, raiz.GetProperty("cardsCreated").GetInt32());
        Assert.Equal(JsonValueKind.Null, raiz.GetProperty("rejectionReason").ValueKind);
        Assert.True(raiz.GetProperty("accepted").GetBoolean());
    }

    [Fact]
    public async Task Post_Md_Invalido_Devuelve_200_Con_Motivo_Y_Conteos_En_Cero()
    {
        // Sin 'materia': el parser marca el archivo inválido. El endpoint igual
        // responde 200, con el motivo del rechazo dentro del resumen.
        var md =
            "---\n" +
            "tipo: Estudio\n" +
            "fecha-estudio: 2020-01-01\n" +
            "---\n" +
            "## Tema: Algo\n" +
            "### Nota: Nota\n" +
            "Cuerpo.\n";

        var cliente = _factory.CreateClient();
        var respuesta = await cliente.PostAsJsonAsync(Ruta, new { content = md });

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        var raiz = json.RootElement;

        // El rechazo viaja como dato en el resumen, con conteos en cero.
        var motivo = raiz.GetProperty("rejectionReason").GetString();
        Assert.False(string.IsNullOrWhiteSpace(motivo));
        Assert.Contains("materia", motivo!, StringComparison.OrdinalIgnoreCase);
        Assert.False(raiz.GetProperty("accepted").GetBoolean());
        Assert.Equal(0, raiz.GetProperty("topicsCreated").GetInt32());
        Assert.Equal(0, raiz.GetProperty("notesCreated").GetInt32());
        Assert.Equal(0, raiz.GetProperty("cardsCreated").GetInt32());
    }
}
