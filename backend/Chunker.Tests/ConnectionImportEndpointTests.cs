using System.Net;
using System.Net.Http.Json;
using Chunker.Application.DTOs.Import;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 8.3 (spec connection-questions): importar una sesión de conexión crea una nota en el tema
/// "Conexiones y escenarios" con el título del texto, las fuentes en su Recurso y las tarjetas en
/// práctica. Sin título, o sin fuentes en una búsqueda profunda, es un error y no se crea nada.
/// </summary>
public class ConnectionImportEndpointTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Importar_Una_Sesion_Crea_La_Nota_Con_Fuentes_Y_Tarjetas_En_Practica()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materia = await SembrarMateriaAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var texto = "# Caché y concurrencia\n## Fuentes\n- Fuente A\n- Fuente B\n===\n¿P1?\n---\nR1\n===\n¿P2?\n---\nR2";
        var resp = await cliente.PostAsJsonAsync("/api/card-updates/apply",
            new CardUpdateRequestDto(texto, new CardUpdateContextDto("connection", SubjectId: materia, Deep: false)));

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var preview = (await resp.Content.ReadFromJsonAsync<CardUpdatePreviewDto>())!;
        Assert.Equal(2, preview.Creates);

        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        var nota = await db.Notes.Include(n => n.Topic).FirstAsync(n => n.Title == "Caché y concurrencia");
        Assert.True(nota.Topic!.IsConnections);
        Assert.Contains("Fuente A", nota.Resource!);
        var tarjetas = await db.Cards.Where(c => c.NoteId == nota.Id).ToListAsync();
        Assert.Equal(2, tarjetas.Count);
        Assert.All(tarjetas, c => Assert.Null(c.ApprovedAt)); // en práctica
    }

    [Fact]
    public async Task Busqueda_Profunda_Sin_Fuentes_Es_Error_Y_No_Crea_Nada()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materia = await SembrarMateriaAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var texto = "# Escenarios de deadlock\n===\n¿P?\n---\nR";
        var resp = await cliente.PostAsJsonAsync("/api/card-updates/apply",
            new CardUpdateRequestDto(texto, new CardUpdateContextDto("connection", SubjectId: materia, Deep: true)));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Equal(0, await ContarNotasAsync(fabrica));
    }

    [Fact]
    public async Task Sin_Titulo_Es_Error_Y_No_Crea_Nada()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materia = await SembrarMateriaAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var texto = "## Fuentes\n- algo\n===\n¿P?\n---\nR";
        var resp = await cliente.PostAsJsonAsync("/api/card-updates/apply",
            new CardUpdateRequestDto(texto, new CardUpdateContextDto("connection", SubjectId: materia, Deep: false)));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        Assert.Equal(0, await ContarNotasAsync(fabrica));
    }

    private static async Task<int> ContarNotasAsync(ChunkerWebApplicationFactory fabrica)
    {
        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        return await db.Notes.CountAsync();
    }

    private static async Task<Guid> SembrarMateriaAsync(ChunkerWebApplicationFactory fabrica)
    {
        var materia = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Ahora });
            return Task.CompletedTask;
        });
        return materia;
    }
}
