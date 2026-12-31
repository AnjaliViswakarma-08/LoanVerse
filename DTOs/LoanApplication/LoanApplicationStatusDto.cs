namespace LoanVerse.DTOs.LoanApplication;

public class LoanApplicationStatusDto
{
    public int ApplicationId { get; set; }

    public int CustomerId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public int? AssignedOfficerId { get; set; }

    public string? AssignedOfficerName { get; set; }

    public decimal RequestedAmount { get; set; }

    public decimal? SanctionedLoanAmount { get; set; }

    public decimal? EmiAmount { get; set; }

    public string? CustomerDecision { get; set; }
}
