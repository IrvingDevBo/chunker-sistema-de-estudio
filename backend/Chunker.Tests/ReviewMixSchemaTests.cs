using Chunker.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chunker.Tests;

/// <summary>
/// Tarea 4.1: esquema de las mezclas guardadas (<c>ReviewMix</c> + puente <c>ReviewMixSubject</c>).
///
/// CONCEPTO: test de CONFIGURACIÓN del modelo EF Core (no de comportamiento). Verifica que el
/// DbContext mapea las dos tablas nuevas con su clave compuesta (ReviewMixId, SubjectId) y que la
/// migración aditiva realmente crea las tablas en la base temporal de la fábrica.
///
/// POR QUÉ: la integridad (la puente no deja ids colgados, borrar una mezcla no toca materias)
/// vive en la BD, no en el código de servicio. Si la configuración se pierde, nada en los tests de
/// servicio lo notaría; por eso se prueba el esquema directamente.
/// </summary>
public class ReviewMixSchemaTests : IClassFixture<ChunkerWebApplicationFactory>
{
    private readonly ChunkerWebApplicationFactory _factory;

    public ReviewMixSchemaTests(ChunkerWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public void Modelo_Mapea_Las_Tablas_ReviewMixes_Y_ReviewMixSubjects()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();

        var tablas = db.Model.GetEntityTypes()
            .Select(e => e.GetTableName())
            .ToHashSet();

        Assert.Contains("ReviewMixes", tablas);
        Assert.Contains("ReviewMixSubjects", tablas);
    }

    [Fact]
    public void Puente_Tiene_Clave_Compuesta_ReviewMixId_SubjectId()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();

        var puente = db.Model.GetEntityTypes()
            .Single(e => e.GetTableName() == "ReviewMixSubjects");

        var columnasClave = puente.FindPrimaryKey()!.Properties
            .Select(p => p.Name)
            .OrderBy(n => n)
            .ToArray();

        Assert.Equal(new[] { "ReviewMixId", "SubjectId" }, columnasClave);
    }

    [Fact]
    public async Task Base_Temporal_Tiene_Las_Tablas_Nuevas_Creadas_Por_La_Migracion()
    {
        // Acceder a Services levanta el host, y Program.cs migra la base temporal (Migrate()).
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();

        var conexion = db.Database.GetDbConnection();
        await conexion.OpenAsync();
        await using var comando = conexion.CreateCommand();
        comando.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table'";

        var tablas = new HashSet<string>();
        await using var lector = await comando.ExecuteReaderAsync();
        while (await lector.ReadAsync())
            tablas.Add(lector.GetString(0));

        Assert.Contains("ReviewMixes", tablas);
        Assert.Contains("ReviewMixSubjects", tablas);
    }
}
