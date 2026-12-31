namespace LoanVerse.DTOs.LoanApproval;

public class LoanApprovalResponseDto
{
    public int ApplicationId { get; set; }

    public int CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public decimal InterestRate { get; set; }

    public decimal RequestedAmount { get; set; }

    public decimal? SanctionedLoanAmount { get; set; }

    public int TenureMonths { get; set; }

    public decimal? EmiAmount { get; set; }

    public decimal? DecidedAmount { get; set; }

    public string? CustomerDecision { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? Remarks { get; set; }
}
