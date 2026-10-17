using Chunker.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace Chunker.Tests;

/// <summary>
/// Verifica el BACKFILL de la migración AprobacionDeTarjetaConBackfill (tarea 2.3)
/// sobre una base SQLite DESCARTABLE (en memoria), nunca la real.
///
/// MÉTODO: se migra hasta la migración ANTERIOR (cuando Cards aún no tiene
/// ApprovedAt), se insertan tarjetas con el esquema viejo por SQL crudo, y recién
/// entonces se aplica la migración nueva. Así se prueba lo que de verdad importa:
/// que al desplegar sobre tarjetas YA existentes, ninguna queda EN PRÁCTICA
/// (ApprovedAt nulo) — si no, el repaso se vaciaría el día del despliegue.
/// </summary>
public class MigracionBackfillAprobacionTests
{
    private const string MigracionAnterior = "20261015222537_AddReviewMixes";

    [Fact]
    public void Backfill_Deja_Aprobadas_Todas_Las_Tarjetas_Preexistentes()
    {
        using var conexion = new SqliteConnection("Data Source=:memory:");
        conexion.Open();

        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(conexion).Options;

        // 1) Migrar SOLO hasta antes de la aprobación: Cards sin la columna nueva.
        using (var contexto = new ChunkerDbContext(opciones))
        {
            var migrador = contexto.GetInfrastructure().GetRequiredService<IMigrator>();
            migrador.Migrate(MigracionAnterior);

            // 2) Insertar tarjetas con el esquema VIEJO (sin ApprovedAt). Apagamos las
            //    FK en ESTA conexión para no tener que sembrar nota/tema/materia: lo que
            //    prueba el test es el backfill, no la integridad referencial.
            using (var pragma = conexion.CreateCommand())
            {
                pragma.CommandText = "PRAGMA foreign_keys = OFF;";
                pragma.ExecuteNonQuery();
            }

            using var cmd = conexion.CreateCommand();
            cmd.CommandText =
                "INSERT INTO Cards (Id, NoteId, Pregunta, Respuesta, CreatedAt) VALUES " +
                "(@i1, @n1, 'q1', 'r1', '2026-01-01T00:00:00'), " +
                "(@i2, @n2, 'q2', 'r2', '2026-02-02T00:00:00');";
            cmd.Parameters.AddWithValue("@i1", Guid.NewGuid().ToString());
            cmd.Parameters.AddWithValue("@n1", Guid.NewGuid().ToString());
            cmd.Parameters.AddWithValue("@i2", Guid.NewGuid().ToString());
            cmd.Parameters.AddWithValue("@n2", Guid.NewGuid().ToString());
            cmd.ExecuteNonQuery();
        }

        // 3) Aplicar la migración nueva (agrega la columna + backfill).
        using (var contexto = new ChunkerDbContext(opciones))
            contexto.Database.Migrate();

        // 4) Ninguna tarjeta queda EN PRÁCTICA, y cada ApprovedAt quedó anclado a su CreatedAt.
        using (var verificar = conexion.CreateCommand())
        {
            verificar.CommandText = "SELECT COUNT(*) FROM Cards WHERE ApprovedAt IS NULL;";
            Assert.Equal(0L, (long)verificar.ExecuteScalar()!);
        }
        using (var anclaje = conexion.CreateCommand())
        {
            anclaje.CommandText = "SELECT COUNT(*) FROM Cards WHERE ApprovedAt <> CreatedAt;";
            Assert.Equal(0L, (long)anclaje.ExecuteScalar()!);
        }
    }
}
