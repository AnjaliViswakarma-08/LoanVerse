namespace LoanVerse.Models;

public class Repayment
{
    public int RepaymentId { get; set; }

    public int ApplicationId { get; set; }

    public decimal OutstandingAmount { get; set; }

    public DateOnly RepaymentDate { get; set; }

    public decimal RepaymentAmount { get; set; }

    public LoanApplication LoanApplication { get; set; } = null!;
}