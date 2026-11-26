using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Phineas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVehicleDefects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "vehicle_defects",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    category = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    severity = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    note = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    reported_by_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reported_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    resolved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    resolved_by_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicle_defects", x => x.id);
                    table.ForeignKey(
                        name: "fk_vehicle_defects_app_users_reported_by_id",
                        column: x => x.reported_by_id,
                        principalTable: "app_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicle_defects_app_users_resolved_by_id",
                        column: x => x.resolved_by_id,
                        principalTable: "app_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicle_defects_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_defects_category",
                table: "vehicle_defects",
                column: "category");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_defects_reported_by_id",
                table: "vehicle_defects",
                column: "reported_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_defects_resolved_by_id",
                table: "vehicle_defects",
                column: "resolved_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_defects_severity",
                table: "vehicle_defects",
                column: "severity");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_defects_vehicle_resolved_at",
                table: "vehicle_defects",
                columns: new[] { "vehicle_id", "resolved_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "vehicle_defects");
        }
    }
}
