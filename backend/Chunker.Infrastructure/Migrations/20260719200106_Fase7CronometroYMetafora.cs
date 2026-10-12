using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chunker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Fase7CronometroYMetafora : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FocoRealSeg",
                table: "PomodoroSessions",
                type: "INTEGER",
                nullable: true);

            // ⚠️ Backfill deliberado: las sesiones anteriores a la Fase 7 eran
            // TODAS de temporizador, así que ese es su valor correcto. El default
            // que genera EF ("") NO convierte al enum ModoSesion y haría fallar
            // la lectura de cualquier sesión histórica.
            migrationBuilder.AddColumn<string>(
                name: "Modo",
                table: "PomodoroSessions",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "Temporizador");

            migrationBuilder.AddColumn<int>(
                name: "NotasRealSeg",
                table: "PomodoroSessions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Metafora",
                table: "Cards",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FocoRealSeg",
                table: "PomodoroSessions");

            migrationBuilder.DropColumn(
                name: "Modo",
                table: "PomodoroSessions");

            migrationBuilder.DropColumn(
                name: "NotasRealSeg",
                table: "PomodoroSessions");

            migrationBuilder.DropColumn(
                name: "Metafora",
                table: "Cards");
        }
    }
}
