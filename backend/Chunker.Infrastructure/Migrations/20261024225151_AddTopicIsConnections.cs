using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chunker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTopicIsConnections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsConnections",
                table: "Topics",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsConnections",
                table: "Topics");
        }
    }
}
