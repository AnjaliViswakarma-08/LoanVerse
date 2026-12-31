namespace LoanVerse.DTOs.LoanOfficer;

public class VerifyKycDto
{
    public int OfficerId { get; set; }

    public string PanNumber { get; set; } = string.Empty;

    // Mock/test 12-digit value only — never submit real Aadhaar numbers.
    public string? AadhaarNumber { get; set; }
}
