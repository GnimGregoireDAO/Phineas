using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Phineas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddStatusHistoryNote : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "vehicles",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<string>(
                name: "note",
                table: "vehicle_status_history",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_status_history_vehicle_changed_at",
                table: "vehicle_status_history",
                columns: new[] { "vehicle_id", "changed_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_vehicle_status_history_vehicle_changed_at",
                table: "vehicle_status_history");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "note",
                table: "vehicle_status_history");
        }
    }
}
