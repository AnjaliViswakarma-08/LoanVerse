using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace LoanVerse.Migrations
{
    /// <inheritdoc />
    public partial class AddEmiScheduleTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "emi_schedule",
                columns: table => new
                {
                    emi_schedule_id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    application_id = table.Column<int>(type: "integer", nullable: false),
                    installment_number = table.Column<int>(type: "integer", nullable: false),
                    due_date = table.Column<DateOnly>(type: "date", nullable: false),
                    emi_amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    principal_component = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    interest_component = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    remaining_balance = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    paid_date = table.Column<DateOnly>(type: "date", nullable: true),
                    repayment_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_emi_schedule", x => x.emi_schedule_id);
                    table.CheckConstraint("ck_emi_schedule_values", "installment_number > 0 AND emi_amount > 0 AND remaining_balance >= 0");
                    table.ForeignKey(
                        name: "FK_emi_schedule_loan_application_application_id",
                        column: x => x.application_id,
                        principalTable: "loan_application",
                        principalColumn: "application_id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_emi_schedule_repayment_repayment_id",
                        column: x => x.repayment_id,
                        principalTable: "repayment",
                        principalColumn: "repayment_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_emi_schedule_application_id_installment_number",
                table: "emi_schedule",
                columns: new[] { "application_id", "installment_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_emi_schedule_repayment_id",
                table: "emi_schedule",
                column: "repayment_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "emi_schedule");
        }
    }
}
