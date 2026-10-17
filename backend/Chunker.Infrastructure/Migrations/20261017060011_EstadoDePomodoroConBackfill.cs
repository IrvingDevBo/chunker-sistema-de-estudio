using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chunker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EstadoDePomodoroConBackfill : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Estado",
                table: "PomodoroSessions",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "PausadoEn",
                table: "PomodoroSessions",
                type: "TEXT",
                nullable: true);

            // BACKFILL (design.md D2, riesgo marcado explícitamente): ninguna sesión
            // histórica puede quedar en "PendienteDeCierre" — ese estado exige una
            // decisión del usuario (¿fue completa o no?) que una fila vieja no puede
            // dar. Antes el estado se INFERÍA de CompletedAt (nulo = abierta/abandonada,
            // con fecha = completa); el backfill reproduce EXACTAMENTE esa misma regla
            // para que ninguna sesión pasada cambie de sentido con el despliegue.
            migrationBuilder.Sql(
                "UPDATE PomodoroSessions SET Estado = CASE WHEN CompletedAt IS NOT NULL THEN 'Completo' ELSE 'Cancelado' END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Estado",
                table: "PomodoroSessions");

            migrationBuilder.DropColumn(
                name: "PausadoEn",
                table: "PomodoroSessions");
        }
    }
}
