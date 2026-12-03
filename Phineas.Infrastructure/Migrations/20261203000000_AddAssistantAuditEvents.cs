using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Phineas.Infrastructure.Persistence;

#nullable disable

namespace Phineas.Infrastructure.Migrations;

[DbContext(typeof(PhineasDbContext))]
[Migration("20261203000000_AddAssistantAuditEvents")]
public partial class AddAssistantAuditEvents : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "assistant_audit_events",
            columns: table => new
            {
                correlation_id = table.Column<Guid>(type: "uuid", nullable: false),
                actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                actor_roles = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                scope = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                provider = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                model = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                outcome = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                sanitized_filters = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                result_count = table.Column<int>(type: "integer", nullable: true),
                duration_milliseconds = table.Column<long>(type: "bigint", nullable: true)
            },
            constraints: table => table.PrimaryKey("pk_assistant_audit_events", x => x.correlation_id));

        migrationBuilder.CreateIndex(
            name: "ix_assistant_audit_events_actor_created_at",
            table: "assistant_audit_events",
            columns: new[] { "actor_user_id", "created_at" });
        migrationBuilder.CreateIndex(
            name: "ix_assistant_audit_events_created_at",
            table: "assistant_audit_events",
            column: "created_at");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "assistant_audit_events");
}
