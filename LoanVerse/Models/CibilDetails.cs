namespace LoanVerse.Models;

public class CibilDetails
{
    public int CibilId { get; set;}
    public string PanNumber { get; set; } = string.Empty;

    public int CustomerId { get; set; }

    public int ApplicationId { get; set; }

    public string? AadhaarNumber { get; set; }

    public string KycStatus { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public decimal Income { get; set; }

    public int? CibilScore { get; set; }

    public decimal? ExistingObligations { get; set; }

    public Customer Customer { get; set; } = null!;

    public LoanApplication LoanApplication { get; set; } = null!;
}