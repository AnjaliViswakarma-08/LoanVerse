namespace LoanVerse.DTOs.Repayment;

public class RecordRepaymentDto
{
    public int ApplicationId { get; set; }

    public decimal RepaymentAmount { get; set; }

    // Defaults to today (UTC) if omitted.
    public DateOnly? RepaymentDate { get; set; }
}
