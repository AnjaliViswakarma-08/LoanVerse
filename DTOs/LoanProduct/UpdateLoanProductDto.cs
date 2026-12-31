namespace LoanVerse.DTOs.LoanProduct;

public class UpdateLoanProductDto
{
    public string ProductName { get; set; } = string.Empty;

    public decimal InterestRate { get; set; }

    public decimal MinimumAmount { get; set; }

    public decimal MaximumAmount { get; set; }
}
