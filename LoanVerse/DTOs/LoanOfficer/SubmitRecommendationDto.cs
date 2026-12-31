namespace LoanVerse.DTOs.LoanOfficer;

public class SubmitRecommendationDto
{
    public int OfficerId { get; set; }

    // Allowed values: "Approve" or "Reject"
    public string Recommendation { get; set; } = string.Empty;

    public string? Remarks { get; set; }
}
