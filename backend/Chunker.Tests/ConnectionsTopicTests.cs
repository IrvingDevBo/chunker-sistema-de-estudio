using Chunker.Application.Services;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tarea 8.1 (spec connection-questions): el esquema tiene <c>Topic.IsConnections</c> (default false), y
/// obtener o crear el tema de conexiones de una materia crea UNO solo, lo encuentra aunque se haya
/// renombrado y nunca crea dos.
/// </summary>
public class ConnectionsTopicTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Los_Temas_Normales_Nacen_Sin_La_Marca()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var tema = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var materia = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = materia, Name = "[TEST] Materia", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = tema, SubjectId = materia, Name = "[TEST] Tema", CreatedAt = Ahora });
            return Task.CompletedTask;
        });

        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        Assert.False((await db.Topics.AsNoTracking().FirstAsync(t => t.Id == tema)).IsConnections);
    }

    [Fact]
    public async Task Crea_Uno_Solo_Y_No_Crea_Dos_En_Llamadas_Repetidas()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materia = await SembrarMateriaAsync(fabrica);

        var primera = await ConServicioAsync(fabrica, s => s.GetOrCreateConnectionsTopicAsync(materia));
        var segunda = await ConServicioAsync(fabrica, s => s.GetOrCreateConnectionsTopicAsync(materia));

        Assert.Equal(primera, segunda);
        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
        Assert.Equal(1, await db.Topics.CountAsync(t => t.SubjectId == materia && t.IsConnections));
    }

    [Fact]
    public async Task Lo_Encuentra_Aunque_Lo_Hayan_Renombrado()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var materia = await SembrarMateriaAsync(fabrica);

        var creado = await ConServicioAsync(fabrica, s => s.GetOrCreateConnectionsTopicAsync(materia));

        // El usuario lo renombra.
        await using (var scope = fabrica.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
            var t = await db.Topics.FirstAsync(x => x.Id == creado);
            t.Name = "Mis conexiones renombradas";
            await db.SaveChangesAsync();
        }

        var otra = await ConServicioAsync(fabrica, s => s.GetOrCreateConnectionsTopicAsync(materia));
        Assert.Equal(creado, otra); // lo reconoce por la marca, no por el nombre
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

    private static async Task<T> ConServicioAsync<T>(ChunkerWebApplicationFactory fabrica, Func<ITopicService, Task<T>> uso)
    {
        using var scope = fabrica.Services.CreateScope();
        return await uso(scope.ServiceProvider.GetRequiredService<ITopicService>());
    }
}
