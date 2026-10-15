using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chunker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReviewMixes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReviewMixes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewMixes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReviewMixSubjects",
                columns: table => new
                {
                    ReviewMixId = table.Column<Guid>(type: "TEXT", nullable: false),
                    SubjectId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReviewMixSubjects", x => new { x.ReviewMixId, x.SubjectId });
                    table.ForeignKey(
                        name: "FK_ReviewMixSubjects_ReviewMixes_ReviewMixId",
                        column: x => x.ReviewMixId,
                        principalTable: "ReviewMixes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReviewMixSubjects_Subjects_SubjectId",
                        column: x => x.SubjectId,
                        principalTable: "Subjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReviewMixSubjects_SubjectId",
                table: "ReviewMixSubjects",
                column: "SubjectId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReviewMixSubjects");

            migrationBuilder.DropTable(
                name: "ReviewMixes");
        }
    }
}
