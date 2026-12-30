using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace LoanVerse.Migrations
{
    /// <inheritdoc />
    public partial class SeedLoanProducts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "loan_product",
                columns: new[] { "product_id", "interest_rate", "maximum_amount", "minimum_amount", "product_name" },
                values: new object[,]
                {
                    { 1, 12.5m, 1000000m, 50000m, "Personal Loan" },
                    { 2, 8.5m, 50000000m, 500000m, "Home Loan" },
                    { 3, 9.0m, 20000000m, 50000m, "Education Loan" },
                    { 4, 10.0m, 25000000m, 100000m, "Vehicle Loan" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "loan_product",
                keyColumn: "product_id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "loan_product",
                keyColumn: "product_id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "loan_product",
                keyColumn: "product_id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "loan_product",
                keyColumn: "product_id",
                keyValue: 4);
        }
    }
}
