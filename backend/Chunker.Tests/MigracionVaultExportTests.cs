using Chunker.Domain.Entities;
using Chunker.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace Chunker.Tests;

/// <summary>
/// Verifica la migración del esquema del puente al vault (tarea 2.2) sobre una base SQLite
/// DESCARTABLE en memoria, nunca la real.
///
/// MÉTODO: igual que <c>MigracionBackfillAprobacionTests</c>. Se migra hasta la migración
/// ANTERIOR (sin las columnas nuevas), se siembra una nota con el esquema viejo y recién
/// entonces se aplica la migración nueva.
///
/// POR QUÉ: la migración NO hace backfill (Irving resetea la base; el puente solo maneja notas
/// nuevas). Pero las filas que YA existen deben quedar válidas: <c>Notes.IsReference</c> es un
/// bool no nulo, y su DEFAULT en la BD es lo que le da valor a esas filas. Si el default faltara,
/// la migración fallaría o dejaría NULLs que rompen la lectura.
/// </summary>
public class MigracionVaultExportTests
{
    private const string MigracionAnterior = "20261017060011_EstadoDePomodoroConBackfill";

    [Fact]
    public void Migracion_Agrega_Las_Columnas_Nuevas_Y_Crea_La_Tabla_VaultExports()
    {
        using var conexion = new SqliteConnection("Data Source=:memory:");
        conexion.Open();
        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(conexion).Options;

        using (var contexto = new ChunkerDbContext(opciones))
            contexto.GetInfrastructure().GetRequiredService<IMigrator>().Migrate(MigracionAnterior);

        Assert.DoesNotContain("IsReference", Columnas(conexion, "Notes"));
        Assert.DoesNotContain("CourseUrl", Columnas(conexion, "Subjects"));
        Assert.DoesNotContain("VideoLocation", Columnas(conexion, "VideoReferences"));
        Assert.DoesNotContain("VaultExports", Tablas(conexion));

        using (var contexto = new ChunkerDbContext(opciones))
            contexto.Database.Migrate();

        Assert.Contains("IsReference", Columnas(conexion, "Notes"));
        Assert.Contains("CourseUrl", Columnas(conexion, "Subjects"));
        Assert.Contains("VideoLocation", Columnas(conexion, "VideoReferences"));
        Assert.Contains("VaultExports", Tablas(conexion));
    }

    [Fact]
    public void Notas_Preexistentes_Quedan_Como_No_Referencia_Sin_Backfill()
    {
        using var conexion = new SqliteConnection("Data Source=:memory:");
        conexion.Open();
        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(conexion).Options;

        using (var contexto = new ChunkerDbContext(opciones))
            contexto.GetInfrastructure().GetRequiredService<IMigrator>().Migrate(MigracionAnterior);

        // Apagamos las FK en ESTA conexión: lo que se prueba es el DEFAULT de la columna,
        // no la integridad referencial (no hace falta sembrar materia ni tema).
        using (var pragma = conexion.CreateCommand())
        {
            pragma.CommandText = "PRAGMA foreign_keys = OFF;";
            pragma.ExecuteNonQuery();
        }

        var idNota = Guid.NewGuid();
        using (var insertar = conexion.CreateCommand())
        {
            insertar.CommandText =
                "INSERT INTO Notes (Id, TopicId, Titulo, Cuerpo, CreatedAt, ContentHash) " +
                "VALUES (@id, @tema, 'nota vieja', 'cuerpo', '2026-01-01T00:00:00', 'hash');";
            insertar.Parameters.AddWithValue("@id", idNota.ToString());
            insertar.Parameters.AddWithValue("@tema", Guid.NewGuid().ToString());
            insertar.ExecuteNonQuery();
        }

        using (var contexto = new ChunkerDbContext(opciones))
            contexto.Database.Migrate();

        using var leer = conexion.CreateCommand();
        leer.CommandText = "SELECT IsReference FROM Notes WHERE Id = @id;";
        leer.Parameters.AddWithValue("@id", idNota.ToString());
        Assert.Equal(0L, Convert.ToInt64(leer.ExecuteScalar()));
    }

    [Fact]
    public async Task VaultExport_Persiste_Y_Se_Lee_Con_Sus_Campos()
    {
        using var conexion = new SqliteConnection("Data Source=:memory:");
        conexion.Open();
        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(conexion).Options;

        using (var contexto = new ChunkerDbContext(opciones))
            contexto.Database.Migrate();

        var idNota = Guid.NewGuid();
        var exportadoEn = new DateTime(2026, 10, 21, 10, 0, 0, DateTimeKind.Utc);

        using (var contexto = new ChunkerDbContext(opciones))
        {
            contexto.VaultExports.Add(new VaultExport
            {
                Id = Guid.NewGuid(),
                SourceKind = "recalled-chunk",
                SourceId = idNota,
                OriginId = "chunker-" + idNota,
                ExportHash = "hash-de-prueba",
                FileName = "Hooks de React (source).md",
                ExportedAt = exportadoEn,
            });
            await contexto.SaveChangesAsync();
        }

        using (var contexto = new ChunkerDbContext(opciones))
        {
            var fila = await contexto.VaultExports.SingleAsync(e => e.SourceId == idNota);

            Assert.Equal("recalled-chunk", fila.SourceKind);
            Assert.Equal("chunker-" + idNota, fila.OriginId);
            Assert.Equal("hash-de-prueba", fila.ExportHash);
            Assert.Equal("Hooks de React (source).md", fila.FileName);
            Assert.Equal(exportadoEn, fila.ExportedAt);
        }
    }

    [Fact]
    public void Nota_Nueva_Nace_Como_No_Referencia_Por_Defecto()
    {
        // Regla de dominio: por defecto una nota se exporta como recalled-chunk (D1).
        Assert.False(new Note().IsReference);
    }

    private static List<string> Columnas(SqliteConnection conexion, string tabla)
    {
        using var comando = conexion.CreateCommand();
        comando.CommandText = $"PRAGMA table_info('{tabla}');";
        using var lector = comando.ExecuteReader();
        var columnas = new List<string>();
        while (lector.Read())
            columnas.Add(lector.GetString(1));
        return columnas;
    }

    private static List<string> Tablas(SqliteConnection conexion)
    {
        using var comando = conexion.CreateCommand();
        comando.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table';";
        using var lector = comando.ExecuteReader();
        var tablas = new List<string>();
        while (lector.Read())
            tablas.Add(lector.GetString(0));
        return tablas;
    }
}
