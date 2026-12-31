namespace LoanVerse.DTOs.Disbursement;

public class DisbursementResponseDto
{
    public int DisbursementId { get; set; }

    public int ApplicationId { get; set; }

    public int CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public decimal DisbursedAmount { get; set; }

    public string TransactionReference { get; set; } = string.Empty;

    public string PaymentMode { get; set; } = string.Empty;

    public string DisbursementStatus { get; set; } = string.Empty;

    public string ApplicationStatus { get; set; } = string.Empty;

    public decimal? OutstandingAmount { get; set; }

    public DateOnly? NextEmiDate { get; set; }

    public DateTime DisbursedAt { get; set; }
}
