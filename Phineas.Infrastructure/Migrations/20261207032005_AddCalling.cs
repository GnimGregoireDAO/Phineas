using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Phineas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCalling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "call_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    conversation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    caller_id = table.Column<Guid>(type: "uuid", nullable: false),
                    recipient_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    termination_reason = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ringing_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    connected_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    connection_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reconnection_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    missed_call_read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    duration_seconds = table.Column<long>(type: "bigint", nullable: false, defaultValue: 0L),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_call_sessions", x => x.id);
                    table.CheckConstraint("ck_call_sessions_accepted_at", "accepted_at IS NULL OR (accepted_at >= created_at AND accepted_at < ringing_expires_at)");
                    table.CheckConstraint("ck_call_sessions_connected_at", "connected_at IS NULL OR (accepted_at IS NOT NULL AND connected_at >= accepted_at)");
                    table.CheckConstraint("ck_call_sessions_connection_expiration", "(status = 'Connecting' AND connection_expires_at IS NOT NULL) OR (status <> 'Connecting' AND connection_expires_at IS NULL)");
                    table.CheckConstraint("ck_call_sessions_duration", "duration_seconds >= 0");
                    table.CheckConstraint("ck_call_sessions_ended_at", "ended_at IS NULL OR ended_at >= COALESCE(connected_at, accepted_at, created_at)");
                    table.CheckConstraint("ck_call_sessions_missed_read", "missed_call_read_at IS NULL OR (status = 'Missed' AND missed_call_read_at >= ended_at)");
                    table.CheckConstraint("ck_call_sessions_participants", "caller_id <> recipient_id");
                    table.CheckConstraint("ck_call_sessions_reconnection_expiration", "(status = 'Reconnecting' AND reconnection_expires_at IS NOT NULL) OR (status <> 'Reconnecting' AND reconnection_expires_at IS NULL)");
                    table.CheckConstraint("ck_call_sessions_ringing_expiration", "ringing_expires_at > created_at");
                    table.CheckConstraint("ck_call_sessions_status", "status IN ('Ringing', 'Connecting', 'Active', 'Reconnecting', 'Completed', 'Missed', 'Declined', 'Cancelled', 'Failed')");
                    table.CheckConstraint("ck_call_sessions_terminal_state", "(status IN ('Completed', 'Missed', 'Declined', 'Cancelled', 'Failed') AND ended_at IS NOT NULL AND termination_reason IS NOT NULL) OR (status IN ('Ringing', 'Connecting', 'Active', 'Reconnecting') AND ended_at IS NULL AND termination_reason IS NULL)");
                    table.CheckConstraint("ck_call_sessions_type", "type IN ('Audio', 'Video')");
                    table.ForeignKey(
                        name: "fk_call_sessions_app_users_caller_id",
                        column: x => x.caller_id,
                        principalTable: "app_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_call_sessions_app_users_recipient_id",
                        column: x => x.recipient_id,
                        principalTable: "app_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_call_sessions_conversations_conversation_id",
                        column: x => x.conversation_id,
                        principalTable: "conversations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "active_call_reservations",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    call_session_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_active_call_reservations", x => x.user_id);
                    table.ForeignKey(
                        name: "fk_active_call_reservations_app_users_user_id",
                        column: x => x.user_id,
                        principalTable: "app_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_active_call_reservations_call_sessions_call_session_id",
                        column: x => x.call_session_id,
                        principalTable: "call_sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_active_call_reservations_call_session_id",
                table: "active_call_reservations",
                column: "call_session_id");

            migrationBuilder.CreateIndex(
                name: "ix_call_sessions_caller_id",
                table: "call_sessions",
                column: "caller_id");

            migrationBuilder.CreateIndex(
                name: "ix_call_sessions_connection_expiration",
                table: "call_sessions",
                column: "connection_expires_at",
                filter: "status = 'Connecting'");

            migrationBuilder.CreateIndex(
                name: "ix_call_sessions_conversation_history",
                table: "call_sessions",
                columns: new[] { "conversation_id", "created_at", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_call_sessions_missed_calls",
                table: "call_sessions",
                columns: new[] { "recipient_id", "missed_call_read_at" },
                filter: "status = 'Missed'");

            migrationBuilder.CreateIndex(
                name: "ix_call_sessions_reconnection_expiration",
                table: "call_sessions",
                column: "reconnection_expires_at",
                filter: "status = 'Reconnecting'");

            migrationBuilder.CreateIndex(
                name: "ix_call_sessions_ringing_expiration",
                table: "call_sessions",
                column: "ringing_expires_at",
                filter: "status = 'Ringing'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "active_call_reservations");

            migrationBuilder.DropTable(
                name: "call_sessions");
        }
    }
}
