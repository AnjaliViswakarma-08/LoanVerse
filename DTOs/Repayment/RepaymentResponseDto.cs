namespace LoanVerse.DTOs.Repayment;

public class RepaymentResponseDto
{
    public int RepaymentId { get; set; }

    public int ApplicationId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public decimal RepaymentAmount { get; set; }

    public decimal OutstandingAmount { get; set; }

    public DateOnly RepaymentDate { get; set; }

    public string ApplicationStatus { get; set; } = string.Empty;

    public DateOnly? NextEmiDate { get; set; }

    public int InstallmentsMarkedPaid { get; set; }
}
