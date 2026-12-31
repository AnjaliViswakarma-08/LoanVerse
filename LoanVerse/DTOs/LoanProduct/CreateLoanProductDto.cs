namespace LoanVerse.DTOs.LoanProduct;

public class CreateLoanProductDto
{
    public string ProductName { get; set; } = string.Empty;

    public decimal InterestRate { get; set; }

    public decimal MinimumAmount { get; set; }

    public decimal MaximumAmount { get; set; }

    public bool IsActive { get; set; } = true;
}
