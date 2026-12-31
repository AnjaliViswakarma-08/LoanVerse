namespace LoanVerse.DTOs.LoanApproval;

public class CustomerDecisionDto
{
    // Allowed values: "Accept" or "Reject"
    public string Decision { get; set; } = string.Empty;

    public string? Remarks { get; set; }
}
