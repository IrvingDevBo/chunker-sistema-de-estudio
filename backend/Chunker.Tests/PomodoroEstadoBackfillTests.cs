using Chunker.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace Chunker.Tests;

/// <summary>
/// Verifica el BACKFILL de la migración EstadoDePomodoroConBackfill (tarea 3.2,
/// design.md D2) sobre una base SQLite DESCARTABLE (en memoria), nunca la real.
///
/// MÉTODO: igual que MigracionBackfillAprobacionTests — se migra hasta la
/// migración ANTERIOR (cuando PomodoroSessions aún no tiene Estado/PausadoEn),
/// se insertan sesiones con el esquema viejo por SQL crudo (unas con
/// CompletedAt, otras sin), y recién entonces se aplica la migración nueva.
/// Lo que importa de verdad: NINGUNA sesión histórica debe quedar en
/// "PendienteDeCierre" — ese estado exige una decisión del usuario que una fila
/// vieja no puede dar; el backfill debe reproducir la regla de inferencia
/// anterior (CompletedAt con fecha → Completo, nulo → Cancelado).
/// </summary>
public class PomodoroEstadoBackfillTests
{
    private const string MigracionAnterior = "20261017013413_AprobacionDeTarjetaConBackfill";

    [Fact]
    public void Backfill_Completa_Las_Terminadas_Y_Cancela_Las_Abiertas_Sin_Dejar_Ninguna_Pendiente()
    {
        using var conexion = new SqliteConnection("Data Source=:memory:");
        conexion.Open();

        var opciones = new DbContextOptionsBuilder<ChunkerDbContext>().UseSqlite(conexion).Options;

        Guid idTerminada = Guid.NewGuid();
        Guid idAbierta = Guid.NewGuid();

        // 1) Migrar SOLO hasta antes del estado explícito: PomodoroSessions sin Estado/PausadoEn.
        using (var contexto = new ChunkerDbContext(opciones))
        {
            var migrador = contexto.GetInfrastructure().GetRequiredService<IMigrator>();
            migrador.Migrate(MigracionAnterior);

            // 2) Insertar sesiones con el esquema VIEJO. Apagamos las FK en ESTA conexión
            //    para no tener que sembrar materia/tema: lo que prueba el test es el
            //    backfill, no la integridad referencial.
            using (var pragma = conexion.CreateCommand())
            {
                pragma.CommandText = "PRAGMA foreign_keys = OFF;";
                pragma.ExecuteNonQuery();
            }

            using var cmd = conexion.CreateCommand();
            cmd.CommandText =
                "INSERT INTO PomodoroSessions " +
                "(Id, SubjectId, TopicId, FaseFocoMin, FaseNotasMin, FaseSinPantallaMin, Modo, StartedAt, CompletedAt) VALUES " +
                "(@idTerminada, @s1, @t1, 25, 5, 3, 'Temporizador', '2026-01-01T00:00:00', '2026-01-01T00:30:00'), " +
                "(@idAbierta, @s2, @t2, 25, 5, 3, 'Temporizador', '2026-02-02T00:00:00', NULL);";
            cmd.Parameters.AddWithValue("@idTerminada", idTerminada.ToString());
            cmd.Parameters.AddWithValue("@s1", Guid.NewGuid().ToString());
            cmd.Parameters.AddWithValue("@t1", Guid.NewGuid().ToString());
            cmd.Parameters.AddWithValue("@idAbierta", idAbierta.ToString());
            cmd.Parameters.AddWithValue("@s2", Guid.NewGuid().ToString());
            cmd.Parameters.AddWithValue("@t2", Guid.NewGuid().ToString());
            cmd.ExecuteNonQuery();
        }

        // 3) Aplicar la migración nueva (agrega las columnas + backfill).
        using (var contexto = new ChunkerDbContext(opciones))
            contexto.Database.Migrate();

        // 4) La que tenía CompletedAt queda "Completo"; la que no, "Cancelado". Y,
        //    sobre todo, NINGUNA sesión queda "PendienteDeCierre".
        using (var verificar = conexion.CreateCommand())
        {
            verificar.CommandText = "SELECT Estado FROM PomodoroSessions WHERE Id = @id;";
            verificar.Parameters.AddWithValue("@id", idTerminada.ToString());
            Assert.Equal("Completo", (string)verificar.ExecuteScalar()!);
        }
        using (var verificar = conexion.CreateCommand())
        {
            verificar.CommandText = "SELECT Estado FROM PomodoroSessions WHERE Id = @id;";
            verificar.Parameters.AddWithValue("@id", idAbierta.ToString());
            Assert.Equal("Cancelado", (string)verificar.ExecuteScalar()!);
        }
        using (var sinPendientes = conexion.CreateCommand())
        {
            sinPendientes.CommandText = "SELECT COUNT(*) FROM PomodoroSessions WHERE Estado = 'PendienteDeCierre';";
            Assert.Equal(0L, (long)sinPendientes.ExecuteScalar()!);
        }
    }
}
