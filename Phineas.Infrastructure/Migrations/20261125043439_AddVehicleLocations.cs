using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Phineas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVehicleLocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "aisle",
                table: "vehicles",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "call_number",
                table: "vehicles",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "located_at",
                table: "vehicles",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "position",
                table: "vehicles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "row",
                table: "vehicles",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "site_id",
                table: "vehicles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "zone",
                table: "vehicles",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "sites",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sites", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "vehicle_location_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    previous_zone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    new_zone = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    previous_call_number = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    new_call_number = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    changed_by_id = table.Column<Guid>(type: "uuid", nullable: false),
                    changed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicle_location_history", x => x.id);
                    table.ForeignKey(
                        name: "fk_vehicle_location_history_app_users_changed_by_id",
                        column: x => x.changed_by_id,
                        principalTable: "app_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicle_location_history_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_call_number",
                table: "vehicles",
                column: "call_number",
                unique: true,
                filter: "call_number IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_site_zone",
                table: "vehicles",
                columns: new[] { "site_id", "zone" });

            migrationBuilder.CreateIndex(
                name: "ux_vehicles_spot",
                table: "vehicles",
                columns: new[] { "site_id", "zone", "aisle", "row", "position" },
                unique: true,
                filter: "site_id IS NOT NULL AND aisle IS NOT NULL AND \"row\" IS NOT NULL AND position IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_sites_code",
                table: "sites",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_location_history_changed_by_id",
                table: "vehicle_location_history",
                column: "changed_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_location_history_vehicle_changed_at",
                table: "vehicle_location_history",
                columns: new[] { "vehicle_id", "changed_at" });

            migrationBuilder.AddForeignKey(
                name: "fk_vehicles_sites_site_id",
                table: "vehicles",
                column: "site_id",
                principalTable: "sites",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // Default dealership so existing rows are never orphaned. Idempotent on the
            // unique code; the same fixed id lets the development seeder find it.
            migrationBuilder.Sql("""
                INSERT INTO sites (id, code, name, is_active, created_at)
                VALUES ('3f2b8a10-9c4d-4e6f-8a2b-1d5c7e9f0a11', 'MTL', 'Montréal - Principal', true, now())
                ON CONFLICT (code) DO NOTHING;
                """);

            migrationBuilder.Sql("""
                UPDATE vehicles AS v
                SET site_id = s.id
                FROM sites AS s
                WHERE s.code = 'MTL' AND v.site_id IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_vehicles_sites_site_id",
                table: "vehicles");

            migrationBuilder.DropTable(
                name: "sites");

            migrationBuilder.DropTable(
                name: "vehicle_location_history");

            migrationBuilder.DropIndex(
                name: "ix_vehicles_call_number",
                table: "vehicles");

            migrationBuilder.DropIndex(
                name: "ix_vehicles_site_zone",
                table: "vehicles");

            migrationBuilder.DropIndex(
                name: "ux_vehicles_spot",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "aisle",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "call_number",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "located_at",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "position",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "row",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "site_id",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "zone",
                table: "vehicles");
        }
    }
}
