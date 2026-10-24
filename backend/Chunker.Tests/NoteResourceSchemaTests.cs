using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Chunker.Tests;

/// <summary>
/// Spec note-resource (A2a, tarea 4.1): el Recurso de la nota es un campo de texto OPCIONAL.
/// Las notas que ya existían quedan con el Recurso vacío (null), sin backfill: la migración
/// <c>AddNoteResource</c> agrega una columna anulable.
///
/// CONCEPTO: test de CONFIGURACIÓN del modelo y del esquema real (no de comportamiento), igual que
/// <c>ReviewMixSchemaTests</c>.
/// </summary>
public class NoteResourceSchemaTests : IClassFixture<ChunkerWebApplicationFactory>
{
    private readonly ChunkerWebApplicationFactory _factory;

    public NoteResourceSchemaTests(ChunkerWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public void Note_Tiene_Propiedad_Resource_Anulable_En_El_Modelo()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();

        var propiedad = db.Model.FindEntityType(typeof(Note))!.FindProperty(nameof(Note.Resource));

        Assert.NotNull(propiedad);
        Assert.True(propiedad!.IsNullable);
    }

    [Fact]
    public async Task Tabla_Notes_Tiene_La_Columna_Resource_Creada_Por_La_Migracion()
    {
        // Acceder a Services levanta el host, y Program.cs migra la base temporal (Migrate()).
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChunkerDbContext>();

        var conexion = db.Database.GetDbConnection();
        await conexion.OpenAsync();
        await using var comando = conexion.CreateCommand();
        comando.CommandText = "SELECT name, \"notnull\" FROM pragma_table_info('Notes') WHERE name = 'Resource'";

        await using var lector = await comando.ExecuteReaderAsync();
        Assert.True(await lector.ReadAsync(), "La columna Notes.Resource no existe: falta la migración.");
        // notnull = 0: la columna admite null, así que las notas existentes quedan sin Recurso.
        Assert.Equal(0, lector.GetInt32(1));
    }
}
