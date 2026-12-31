namespace LoanVerse.DTOs.LoanOfficer;

public class ReviewActionResponseDto
{
    public int ApplicationId { get; set; }

    public int OfficerId { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? Remarks { get; set; }

    public string Message { get; set; } = string.Empty;
}
