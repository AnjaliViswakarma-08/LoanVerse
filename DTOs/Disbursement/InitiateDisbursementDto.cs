namespace LoanVerse.DTOs.Disbursement;

public class InitiateDisbursementDto
{
    // Allowed values: "NEFT", "RTGS", "IMPS", "BankTransfer"
    public string PaymentMode { get; set; } = "NEFT";
}
