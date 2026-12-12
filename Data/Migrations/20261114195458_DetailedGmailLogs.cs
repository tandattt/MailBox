using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Mailbox.Data.Migrations
{
    /// <inheritdoc />
    public partial class DetailedGmailLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "RequestTimestamp",
                table: "webhook_attempts",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "ResponseHeadersJson",
                table: "webhook_attempts",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DeliveryAttempt",
                table: "gmail_notifications",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PublishedAtUtc",
                table: "gmail_notifications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RawGmailJson",
                table: "email_messages",
                type: "jsonb",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RequestTimestamp",
                table: "webhook_attempts");

            migrationBuilder.DropColumn(
                name: "ResponseHeadersJson",
                table: "webhook_attempts");

            migrationBuilder.DropColumn(
                name: "DeliveryAttempt",
                table: "gmail_notifications");

            migrationBuilder.DropColumn(
                name: "PublishedAtUtc",
                table: "gmail_notifications");

            migrationBuilder.DropColumn(
                name: "RawGmailJson",
                table: "email_messages");
        }
    }
}
