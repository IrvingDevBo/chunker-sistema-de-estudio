using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chunker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVaultExport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "VideoLocation",
                table: "VideoReferences",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CourseUrl",
                table: "Subjects",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsReference",
                table: "Notes",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "VaultExports",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    SourceKind = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    SourceId = table.Column<Guid>(type: "TEXT", nullable: false),
                    OriginId = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ExportHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    FileName = table.Column<string>(type: "TEXT", maxLength: 300, nullable: false),
                    ExportedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VaultExports", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VaultExports_SourceKind_SourceId",
                table: "VaultExports",
                columns: new[] { "SourceKind", "SourceId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VaultExports");

            migrationBuilder.DropColumn(
                name: "VideoLocation",
                table: "VideoReferences");

            migrationBuilder.DropColumn(
                name: "CourseUrl",
                table: "Subjects");

            migrationBuilder.DropColumn(
                name: "IsReference",
                table: "Notes");
        }
    }
}
