namespace LoanVerse.DTOs.Repayment;

public class OutstandingBalanceDto
{
    public int ApplicationId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public decimal? SanctionedLoanAmount { get; set; }

    public decimal TotalPaidAmount { get; set; }

    public decimal? OutstandingAmount { get; set; }

    public decimal? EmiAmount { get; set; }

    public DateOnly? NextEmiDate { get; set; }

    public int PaidInstallments { get; set; }

    public int RemainingInstallments { get; set; }

    public string ApplicationStatus { get; set; } = string.Empty;
}
