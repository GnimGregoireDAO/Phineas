using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Phineas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVehicleDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "color",
                table: "vehicles",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "vehicles",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "vin",
                table: "vehicles",
                type: "character varying(17)",
                maxLength: 17,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_status",
                table: "vehicles",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_vin",
                table: "vehicles",
                column: "vin",
                unique: true,
                filter: "vin IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_vehicles_status",
                table: "vehicles");

            migrationBuilder.DropIndex(
                name: "ix_vehicles_vin",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "color",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "description",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "vin",
                table: "vehicles");
        }
    }
}
