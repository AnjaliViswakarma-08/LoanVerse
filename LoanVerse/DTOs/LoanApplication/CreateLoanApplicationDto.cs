namespace LoanVerse.DTOs.LoanApplication;

public class CreateLoanApplicationDto
{
    public int CustomerId { get; set; }

    public int ProductId { get; set; }

    public decimal RequestedAmount { get; set; }

    public int TenureMonths { get; set; }

    public string LoanPurpose { get; set; } = string.Empty;

    public decimal MonthlyIncome { get; set; }
}
