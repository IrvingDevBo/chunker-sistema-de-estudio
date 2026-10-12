using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chunker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Fase8ModoTrabajo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TiempoEstimadoMin",
                table: "Topics",
                type: "INTEGER",
                nullable: true);

            // ⚠️ Backfill deliberado (misma trampa que `Modo` en la Fase 7,
            // nota #10 de COMANDOS): el default que genera EF para un enum
            // nuevo es "" — cadena vacía que NO convierte a TipoMateria y haría
            // fallar la lectura de cualquier materia existente. Todas las
            // materias previas a esta fase eran de estudio.
            migrationBuilder.AddColumn<string>(
                name: "Tipo",
                table: "Subjects",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "Estudio");

            migrationBuilder.AddColumn<string>(
                name: "Bitacora",
                table: "PomodoroSessions",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EstimadoMin",
                table: "PomodoroSessions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Logrado",
                table: "PomodoroSessions",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Objetivo",
                table: "PomodoroSessions",
                type: "TEXT",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Pendientes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    TopicId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Texto = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    CreadoEnSesionId = table.Column<Guid>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ResueltoAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Pendientes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Pendientes_PomodoroSessions_CreadoEnSesionId",
                        column: x => x.CreadoEnSesionId,
                        principalTable: "PomodoroSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Pendientes_Topics_TopicId",
                        column: x => x.TopicId,
                        principalTable: "Topics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Pendientes_CreadoEnSesionId",
                table: "Pendientes",
                column: "CreadoEnSesionId");

            migrationBuilder.CreateIndex(
                name: "IX_Pendientes_TopicId",
                table: "Pendientes",
                column: "TopicId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Pendientes");

            migrationBuilder.DropColumn(
                name: "TiempoEstimadoMin",
                table: "Topics");

            migrationBuilder.DropColumn(
                name: "Tipo",
                table: "Subjects");

            migrationBuilder.DropColumn(
                name: "Bitacora",
                table: "PomodoroSessions");

            migrationBuilder.DropColumn(
                name: "EstimadoMin",
                table: "PomodoroSessions");

            migrationBuilder.DropColumn(
                name: "Logrado",
                table: "PomodoroSessions");

            migrationBuilder.DropColumn(
                name: "Objetivo",
                table: "PomodoroSessions");
        }
    }
}
