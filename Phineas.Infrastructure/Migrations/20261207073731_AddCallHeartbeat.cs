using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Phineas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCallHeartbeat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "caller_last_heartbeat_at",
                table: "call_sessions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "recipient_last_heartbeat_at",
                table: "call_sessions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_call_sessions_caller_heartbeat",
                table: "call_sessions",
                column: "caller_last_heartbeat_at",
                filter: "status = 'Active'");

            migrationBuilder.CreateIndex(
                name: "ix_call_sessions_recipient_heartbeat",
                table: "call_sessions",
                column: "recipient_last_heartbeat_at",
                filter: "status = 'Active'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_call_sessions_heartbeat_state",
                table: "call_sessions",
                sql: "(status = 'Active' AND caller_last_heartbeat_at IS NOT NULL AND recipient_last_heartbeat_at IS NOT NULL) OR (status <> 'Active' AND caller_last_heartbeat_at IS NULL AND recipient_last_heartbeat_at IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_call_sessions_heartbeat_timestamp",
                table: "call_sessions",
                sql: "(caller_last_heartbeat_at IS NULL OR (connected_at IS NOT NULL AND caller_last_heartbeat_at >= connected_at)) AND (recipient_last_heartbeat_at IS NULL OR (connected_at IS NOT NULL AND recipient_last_heartbeat_at >= connected_at))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_call_sessions_caller_heartbeat",
                table: "call_sessions");

            migrationBuilder.DropIndex(
                name: "ix_call_sessions_recipient_heartbeat",
                table: "call_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_call_sessions_heartbeat_state",
                table: "call_sessions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_call_sessions_heartbeat_timestamp",
                table: "call_sessions");

            migrationBuilder.DropColumn(
                name: "caller_last_heartbeat_at",
                table: "call_sessions");

            migrationBuilder.DropColumn(
                name: "recipient_last_heartbeat_at",
                table: "call_sessions");
        }
    }
}
