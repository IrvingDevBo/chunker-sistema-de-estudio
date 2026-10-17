using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chunker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AprobacionDeTarjetaConBackfill : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "Cards",
                type: "TEXT",
                nullable: true);

            // BACKFILL (design.md, Migration Plan paso 2): sellar ApprovedAt en TODAS
            // las tarjetas existentes para que queden APROBADAS. SIN esto, al desplegar
            // el filtro nuevo dejaría el repaso en CERO el día del despliegue: muchas
            // tarjetas llevan meses de historial de repaso real, y ponerlas en práctica
            // las sacaría de la cola. Se ancla a CreatedAt (su fecha real de alta): eran
            // material de repaso desde que se crearon, así la fecha no miente. El usuario
            // puede devolver a la práctica los temas que considere que no estaban listos.
            migrationBuilder.Sql(
                "UPDATE Cards SET ApprovedAt = CreatedAt WHERE ApprovedAt IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "Cards");
        }
    }
}
