using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanVerse.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationAndContactStatusFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "created_at",
                table: "notification",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "NOW()");

            migrationBuilder.AddColumn<bool>(
                name: "is_read",
                table: "notification",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "contact_us",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Open");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "created_at",
                table: "notification");

            migrationBuilder.DropColumn(
                name: "is_read",
                table: "notification");

            migrationBuilder.DropColumn(
                name: "status",
                table: "contact_us");
        }
    }
}
