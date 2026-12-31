namespace LoanVerse.DTOs.CibilKyc;

public class KycStatusResponseDto
{
    public int ApplicationId { get; set; }

    public int CustomerId { get; set; }

    public string PanNumber { get; set; } = string.Empty;

    public string? AadhaarMasked { get; set; }

    public string KycStatus { get; set; } = string.Empty;

    public string ApplicationStatus { get; set; } = string.Empty;
}
