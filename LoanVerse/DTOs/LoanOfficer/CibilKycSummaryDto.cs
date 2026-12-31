namespace LoanVerse.DTOs.LoanOfficer;

public class CibilKycSummaryDto
{
    public int CibilId { get; set; }

    public int ApplicationId { get; set; }

    public int CustomerId { get; set; }

    public string PanNumber { get; set; } = string.Empty;

    public string? AadhaarNumber { get; set; }

    public string KycStatus { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public decimal Income { get; set; }

    public int? CibilScore { get; set; }

    public string? RiskCategory { get; set; }

    public decimal? ExistingObligations { get; set; }
}
