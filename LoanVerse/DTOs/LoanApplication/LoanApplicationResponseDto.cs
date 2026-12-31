namespace LoanVerse.DTOs.LoanApplication;

public class LoanApplicationResponseDto
{
    public int ApplicationId { get; set; }

    public int CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public int ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public decimal InterestRate { get; set; }

    public decimal RequestedAmount { get; set; }

    public int TenureMonths { get; set; }

    public string LoanPurpose { get; set; } = string.Empty;

    public decimal MonthlyIncome { get; set; }

    public int? AssignedOfficerId { get; set; }

    public string? AssignedOfficerName { get; set; }

    public string Status { get; set; } = string.Empty;

    public decimal? SanctionedLoanAmount { get; set; }

    public decimal? OutstandingAmount { get; set; }

    public decimal? EmiAmount { get; set; }

    public DateOnly? NextEmiDate { get; set; }

    public decimal? DecidedAmount { get; set; }

    public string? CustomerDecision { get; set; }
}
