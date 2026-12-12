using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mailbox.Data.Migrations
{
    /// <inheritdoc />
    public partial class RetryCurrentWebhookUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AttemptCycleStart",
                table: "webhook_deliveries",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RequestUrl",
                table: "webhook_attempts",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE webhook_attempts AS attempt
                SET "RequestUrl" = delivery."WebhookUrl"
                FROM webhook_deliveries AS delivery
                WHERE attempt."DeliveryId" = delivery."Id";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AttemptCycleStart",
                table: "webhook_deliveries");

            migrationBuilder.DropColumn(
                name: "RequestUrl",
                table: "webhook_attempts");
        }
    }
}
