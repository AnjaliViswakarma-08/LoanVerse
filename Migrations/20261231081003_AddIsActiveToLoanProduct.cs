using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanVerse.Migrations
{
    /// <inheritdoc />
    public partial class AddIsActiveToLoanProduct : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_active",
                table: "loan_product",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.UpdateData(
                table: "loan_product",
                keyColumn: "product_id",
                keyValue: 1,
                column: "is_active",
                value: true);

            migrationBuilder.UpdateData(
                table: "loan_product",
                keyColumn: "product_id",
                keyValue: 2,
                column: "is_active",
                value: true);

            migrationBuilder.UpdateData(
                table: "loan_product",
                keyColumn: "product_id",
                keyValue: 3,
                column: "is_active",
                value: true);

            migrationBuilder.UpdateData(
                table: "loan_product",
                keyColumn: "product_id",
                keyValue: 4,
                column: "is_active",
                value: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_active",
                table: "loan_product");
        }
    }
}
