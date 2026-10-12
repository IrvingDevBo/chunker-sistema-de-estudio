using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chunker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Fase6Rondas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RondasPractica",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Modo = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CerradaAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RondasPractica", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RespuestasRonda",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    RondaPracticaId = table.Column<Guid>(type: "TEXT", nullable: false),
                    CardId = table.Column<Guid>(type: "TEXT", nullable: true),
                    Orden = table.Column<int>(type: "INTEGER", nullable: false),
                    MiRespuesta = table.Column<string>(type: "TEXT", maxLength: 8000, nullable: true),
                    Resultado = table.Column<string>(type: "TEXT", maxLength: 10, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RespuestasRonda", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RespuestasRonda_Cards_CardId",
                        column: x => x.CardId,
                        principalTable: "Cards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_RespuestasRonda_RondasPractica_RondaPracticaId",
                        column: x => x.RondaPracticaId,
                        principalTable: "RondasPractica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RondaTemas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    RondaPracticaId = table.Column<Guid>(type: "TEXT", nullable: false),
                    TopicId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RondaTemas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RondaTemas_RondasPractica_RondaPracticaId",
                        column: x => x.RondaPracticaId,
                        principalTable: "RondasPractica",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RondaTemas_Topics_TopicId",
                        column: x => x.TopicId,
                        principalTable: "Topics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RespuestasRonda_CardId",
                table: "RespuestasRonda",
                column: "CardId");

            migrationBuilder.CreateIndex(
                name: "IX_RespuestasRonda_RondaPracticaId",
                table: "RespuestasRonda",
                column: "RondaPracticaId");

            migrationBuilder.CreateIndex(
                name: "IX_RondaTemas_RondaPracticaId",
                table: "RondaTemas",
                column: "RondaPracticaId");

            migrationBuilder.CreateIndex(
                name: "IX_RondaTemas_TopicId",
                table: "RondaTemas",
                column: "TopicId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RespuestasRonda");

            migrationBuilder.DropTable(
                name: "RondaTemas");

            migrationBuilder.DropTable(
                name: "RondasPractica");
        }
    }
}
