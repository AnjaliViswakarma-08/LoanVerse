using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace LoanVerse.Migrations
{
    /// <inheritdoc />
    public partial class AddDisbursementTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "disbursement",
                columns: table => new
                {
                    disbursement_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    application_id = table.Column<int>(type: "integer", nullable: false),
                    disbursed_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    transaction_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    payment_mode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    disbursed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_disbursement", x => x.disbursement_id);
                    table.CheckConstraint("ck_disbursement_amount", "disbursed_amount > 0");
                    table.ForeignKey(
                        name: "FK_disbursement_loan_application_application_id",
                        column: x => x.application_id,
                        principalTable: "loan_application",
                        principalColumn: "application_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_disbursement_application_id",
                table: "disbursement",
                column: "application_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_disbursement_transaction_reference",
                table: "disbursement",
                column: "transaction_reference",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "disbursement");
        }
    }
}
