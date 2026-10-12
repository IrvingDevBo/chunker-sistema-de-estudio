using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chunker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Fase11MarcasDeRonda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "MarcadaEn",
                table: "RespuestasRonda",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MetaforaConProblema",
                table: "RespuestasRonda",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Observacion",
                table: "RespuestasRonda",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PreguntaConProblema",
                table: "RespuestasRonda",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MarcadaEn",
                table: "RespuestasRonda");

            migrationBuilder.DropColumn(
                name: "MetaforaConProblema",
                table: "RespuestasRonda");

            migrationBuilder.DropColumn(
                name: "Observacion",
                table: "RespuestasRonda");

            migrationBuilder.DropColumn(
                name: "PreguntaConProblema",
                table: "RespuestasRonda");
        }
    }
}
