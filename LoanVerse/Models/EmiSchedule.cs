namespace LoanVerse.Models;

public class EmiSchedule
{
    public int EmiScheduleId { get; set; }

    public int ApplicationId { get; set; }

    public int InstallmentNumber { get; set; }

    public DateOnly DueDate { get; set; }

    public decimal EmiAmount { get; set; }

    public decimal PrincipalComponent { get; set; }

    public decimal InterestComponent { get; set; }

    public decimal RemainingBalance { get; set; }

    // "Pending", "Paid", or "Overdue"
    public string Status { get; set; } = "Pending";

    public DateOnly? PaidDate { get; set; }

    public int? RepaymentId { get; set; }

    // Navigation properties
    public LoanApplication LoanApplication { get; set; } = null!;

    public Repayment? Repayment { get; set; }
}
