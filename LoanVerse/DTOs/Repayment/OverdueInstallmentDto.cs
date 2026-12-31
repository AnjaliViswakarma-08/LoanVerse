namespace LoanVerse.DTOs.Repayment;

public class OverdueInstallmentDto
{
    public int EmiScheduleId { get; set; }

    public int ApplicationId { get; set; }

    public int CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public int InstallmentNumber { get; set; }

    public DateOnly DueDate { get; set; }

    public decimal EmiAmount { get; set; }

    public int DaysOverdue { get; set; }
}
