using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Phineas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_transactions_vehicle_id",
                table: "transactions");

            migrationBuilder.AlterColumn<string>(
                name: "payment_method",
                table: "direct_transactions",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<DateTime>(
                name: "paid_at",
                table: "direct_transactions",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AddColumn<string>(
                name: "stripe_payment_intent_id",
                table: "direct_transactions",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_transactions_vehicle_pending",
                table: "transactions",
                column: "vehicle_id",
                unique: true,
                filter: "status = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "ix_direct_transactions_stripe_payment_intent_id",
                table: "direct_transactions",
                column: "stripe_payment_intent_id",
                unique: true,
                filter: "stripe_payment_intent_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_transactions_vehicle_pending",
                table: "transactions");

            migrationBuilder.DropIndex(
                name: "ix_direct_transactions_stripe_payment_intent_id",
                table: "direct_transactions");

            migrationBuilder.DropColumn(
                name: "stripe_payment_intent_id",
                table: "direct_transactions");

            migrationBuilder.AlterColumn<string>(
                name: "payment_method",
                table: "direct_transactions",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32);

            migrationBuilder.AlterColumn<DateTime>(
                name: "paid_at",
                table: "direct_transactions",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_transactions_vehicle_id",
                table: "transactions",
                column: "vehicle_id");
        }
    }
}
