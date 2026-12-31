namespace LoanVerse.DTOs.Repayment;

public class EmiScheduleItemDto
{
    public int EmiScheduleId { get; set; }

    public int ApplicationId { get; set; }

    public int InstallmentNumber { get; set; }

    public DateOnly DueDate { get; set; }

    public decimal EmiAmount { get; set; }

    public decimal PrincipalComponent { get; set; }

    public decimal InterestComponent { get; set; }

    public decimal RemainingBalance { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateOnly? PaidDate { get; set; }

    public int? RepaymentId { get; set; }

    public int DaysOverdue { get; set; }
}
