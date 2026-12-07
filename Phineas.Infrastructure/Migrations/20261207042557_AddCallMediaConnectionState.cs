using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Phineas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCallMediaConnectionState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "caller_media_connected",
                table: "call_sessions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "media_connection_generation",
                table: "call_sessions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "recipient_media_connected",
                table: "call_sessions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "ck_call_sessions_active_media",
                table: "call_sessions",
                sql: "status <> 'Active' OR (caller_media_connected = TRUE AND recipient_media_connected = TRUE)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_call_sessions_inactive_media",
                table: "call_sessions",
                sql: "status IN ('Connecting', 'Active', 'Reconnecting') OR (caller_media_connected = FALSE AND recipient_media_connected = FALSE)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_call_sessions_media_generation",
                table: "call_sessions",
                sql: "media_connection_generation >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_call_sessions_active_media",
                table: "call_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_call_sessions_inactive_media",
                table: "call_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_call_sessions_media_generation",
                table: "call_sessions");

            migrationBuilder.DropColumn(
                name: "caller_media_connected",
                table: "call_sessions");

            migrationBuilder.DropColumn(
                name: "media_connection_generation",
                table: "call_sessions");

            migrationBuilder.DropColumn(
                name: "recipient_media_connected",
                table: "call_sessions");
        }
    }
}
