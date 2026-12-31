namespace LoanVerse.Models;

public class Disbursement
{
    public int DisbursementId { get; set; }

    public int ApplicationId { get; set; }

    public decimal DisbursedAmount { get; set; }

    public string TransactionReference { get; set; } = string.Empty;

    public string PaymentMode { get; set; } = "NEFT";

    public string Status { get; set; } = "Completed";

    public DateTime DisbursedAt { get; set; }

    // Navigation property
    public LoanApplication LoanApplication { get; set; } = null!;
}
