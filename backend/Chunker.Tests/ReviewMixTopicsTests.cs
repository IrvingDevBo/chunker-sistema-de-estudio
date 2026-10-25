using System.Net;
using System.Net.Http.Json;
using Chunker.Application.DTOs.ReviewMixes;
using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Chunker.Tests;

/// <summary>
/// Tareas 9.1 y 9.2 (spec scoped-review): esquema de la tabla <c>ReviewMixTopics</c> y comportamiento de
/// las mezclas de temas (crear con temas de dos materias, rechazar vacía o con materias y temas a la vez,
/// listar con la materia de cada tema, borrar un tema la deja con los restantes).
/// </summary>
public class ReviewMixTopicsTests
{
    private static readonly DateTime Ahora = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);

    // ---------- 9.1 esquema ----------

    [Fact]
    public void Modelo_Mapea_La_Tabla_ReviewMixTopics_Con_Clave_Compuesta()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        using var scope = fabrica.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();

        var entidad = db.Model.FindEntityType(typeof(ReviewMixTopic))!;
        Assert.Equal("ReviewMixTopics", entidad.GetTableName());
        var clave = entidad.FindPrimaryKey()!.Properties.Select(p => p.Name).ToHashSet();
        Assert.Equal(new HashSet<string> { "ReviewMixId", "TopicId" }, clave);
    }

    // ---------- 9.2 comportamiento ----------

    [Fact]
    public async Task Crea_Una_Mezcla_De_Temas_De_Dos_Materias_Y_La_Lista_Con_La_Materia_De_Cada_Tema()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (t1, t2, _) = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var resp = await cliente.PostAsJsonAsync("/api/review-mixes",
            new CreateReviewMixDto("Concurrencia", TopicIds: new[] { t1, t2 }));
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);

        var lista = await cliente.GetFromJsonAsync<List<ReviewMixDto>>("/api/review-mixes");
        var mezcla = Assert.Single(lista!, m => m.Name == "Concurrencia");
        Assert.Equal(2, mezcla.Topics.Count);
        Assert.Contains(mezcla.Topics, t => t.SubjectName == "[TEST] C#");
        Assert.Contains(mezcla.Topics, t => t.SubjectName == "[TEST] SO");
        Assert.Empty(mezcla.SubjectIds);
    }

    [Fact]
    public async Task Rechaza_Una_Mezcla_Vacia()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var cliente = fabrica.CreateClient();

        var resp = await cliente.PostAsJsonAsync("/api/review-mixes", new CreateReviewMixDto("Vacía"));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Rechaza_Una_Mezcla_Con_Materias_Y_Temas_A_La_Vez()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (t1, _, materiaCs) = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        var resp = await cliente.PostAsJsonAsync("/api/review-mixes",
            new CreateReviewMixDto("Mixta", SubjectIds: new[] { materiaCs }, TopicIds: new[] { t1 }));

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

    [Fact]
    public async Task Borrar_Un_Tema_Deja_La_Mezcla_Con_Los_Restantes()
    {
        using var fabrica = new ChunkerWebApplicationFactory();
        var (t1, t2, _) = await SembrarAsync(fabrica);
        var cliente = fabrica.CreateClient();

        await cliente.PostAsJsonAsync("/api/review-mixes",
            new CreateReviewMixDto("Concurrencia", TopicIds: new[] { t1, t2 }));

        // Borrar el tema t1 (cascada en la puente).
        await using (var scope = fabrica.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();
            db.Topics.Remove(await db.Topics.FirstAsync(t => t.Id == t1));
            await db.SaveChangesAsync();
        }

        var lista = await cliente.GetFromJsonAsync<List<ReviewMixDto>>("/api/review-mixes");
        var mezcla = Assert.Single(lista!, m => m.Name == "Concurrencia");
        var tema = Assert.Single(mezcla.Topics); // queda solo t2
        Assert.Equal(t2, tema.TopicId);
    }

    private static async Task<(Guid T1, Guid T2, Guid MateriaCs)> SembrarAsync(ChunkerWebApplicationFactory fabrica)
    {
        var t1 = Guid.NewGuid();
        var t2 = Guid.NewGuid();
        var cs = Guid.NewGuid();
        await fabrica.SeedAsync(db =>
        {
            var so = Guid.NewGuid();
            db.Subjects.Add(new Subject { Id = cs, Name = "[TEST] C#", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Subjects.Add(new Subject { Id = so, Name = "[TEST] SO", Type = SubjectType.Study, CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = t1, SubjectId = cs, Name = "[TEST] Hilos", CreatedAt = Ahora });
            db.Topics.Add(new Topic { Id = t2, SubjectId = so, Name = "[TEST] Planificador", CreatedAt = Ahora });
            return Task.CompletedTask;
        });
        return (t1, t2, cs);
    }
}
