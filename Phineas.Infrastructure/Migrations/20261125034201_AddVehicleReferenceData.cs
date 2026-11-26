using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Phineas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVehicleReferenceData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "make_id",
                table: "vehicles",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "model_id",
                table: "vehicles",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "vehicle_makes",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    normalized_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    source = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    used_count = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicle_makes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "vehicle_models",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    make_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    normalized_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    source = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    used_count = table.Column<int>(type: "integer", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicle_models", x => x.id);
                    table.ForeignKey(
                        name: "fk_vehicle_models_vehicle_makes_make_id",
                        column: x => x.make_id,
                        principalTable: "vehicle_makes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_make_id",
                table: "vehicles",
                column: "make_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_model_id",
                table: "vehicles",
                column: "model_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_makes_is_active",
                table: "vehicle_makes",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_makes_normalized_name",
                table: "vehicle_makes",
                column: "normalized_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_models_make_normalized_name",
                table: "vehicle_models",
                columns: new[] { "make_id", "normalized_name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_vehicles_vehicle_makes_make_id",
                table: "vehicles",
                column: "make_id",
                principalTable: "vehicle_makes",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_vehicles_vehicle_models_model_id",
                table: "vehicles",
                column: "model_id",
                principalTable: "vehicle_models",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            // Backfill (expand phase). Idempotent: re-running after a partial apply
            // neither duplicates an entry nor loses an assignment. The comparison key
            // mirrors ReferenceNameRules.NormalizeKey (trim, collapsed spaces, accents
            // removed, upper case).
            migrationBuilder.Sql("""
                INSERT INTO vehicle_makes (id, name, normalized_name, source, used_count, is_active, created_by_id, created_at)
                SELECT gen_random_uuid(),
                       regexp_replace(initcap(btrim(min(v.make))), '\s+', ' ', 'g'),
                       upper(btrim(regexp_replace(unaccent(v.make), '\s+', ' ', 'g'))),
                       'System',
                       count(*)::int,
                       true,
                       NULL,
                       now()
                FROM vehicles v
                WHERE v.make IS NOT NULL AND v.make_id IS NULL
                GROUP BY upper(btrim(regexp_replace(unaccent(v.make), '\s+', ' ', 'g')))
                ON CONFLICT (normalized_name) DO NOTHING;
                """);

            migrationBuilder.Sql("""
                UPDATE vehicles AS v
                SET make_id = m.id
                FROM vehicle_makes AS m
                WHERE v.make_id IS NULL
                  AND m.normalized_name = upper(btrim(regexp_replace(unaccent(v.make), '\s+', ' ', 'g')));
                """);

            migrationBuilder.Sql("""
                INSERT INTO vehicle_models (id, make_id, name, normalized_name, source, used_count, is_active, created_by_id, created_at)
                SELECT gen_random_uuid(),
                       m.id,
                       regexp_replace(initcap(btrim(min(v.model))), '\s+', ' ', 'g'),
                       upper(btrim(regexp_replace(unaccent(v.model), '\s+', ' ', 'g'))),
                       'System',
                       count(*)::int,
                       true,
                       NULL,
                       now()
                FROM vehicles v
                JOIN vehicle_makes AS m ON m.normalized_name = upper(btrim(regexp_replace(unaccent(v.make), '\s+', ' ', 'g')))
                WHERE v.model IS NOT NULL AND v.model_id IS NULL
                GROUP BY m.id, upper(btrim(regexp_replace(unaccent(v.model), '\s+', ' ', 'g')))
                ON CONFLICT (make_id, normalized_name) DO NOTHING;
                """);

            migrationBuilder.Sql("""
                UPDATE vehicles AS v
                SET model_id = mm.id
                FROM vehicle_models AS mm
                WHERE v.model_id IS NULL
                  AND mm.make_id = v.make_id
                  AND mm.normalized_name = upper(btrim(regexp_replace(unaccent(v.model), '\s+', ' ', 'g')));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_vehicles_vehicle_makes_make_id",
                table: "vehicles");

            migrationBuilder.DropForeignKey(
                name: "fk_vehicles_vehicle_models_model_id",
                table: "vehicles");

            migrationBuilder.DropTable(
                name: "vehicle_models");

            migrationBuilder.DropTable(
                name: "vehicle_makes");

            migrationBuilder.DropIndex(
                name: "ix_vehicles_make_id",
                table: "vehicles");

            migrationBuilder.DropIndex(
                name: "ix_vehicles_model_id",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "make_id",
                table: "vehicles");

            migrationBuilder.DropColumn(
                name: "model_id",
                table: "vehicles");
        }
    }
}
