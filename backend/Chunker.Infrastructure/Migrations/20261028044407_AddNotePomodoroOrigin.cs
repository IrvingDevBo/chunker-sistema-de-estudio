using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chunker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddNotePomodoroOrigin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PomodoroSessionId",
                table: "Notes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Notes_PomodoroSessionId",
                table: "Notes",
                column: "PomodoroSessionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Notes_PomodoroSessions_PomodoroSessionId",
                table: "Notes",
                column: "PomodoroSessionId",
                principalTable: "PomodoroSessions",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notes_PomodoroSessions_PomodoroSessionId",
                table: "Notes");

            migrationBuilder.DropIndex(
                name: "IX_Notes_PomodoroSessionId",
                table: "Notes");

            migrationBuilder.DropColumn(
                name: "PomodoroSessionId",
                table: "Notes");
        }
    }
}
