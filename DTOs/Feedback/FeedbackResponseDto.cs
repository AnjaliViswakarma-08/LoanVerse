namespace LoanVerse.DTOs.Feedback;

public class FeedbackResponseDto
{
    public int FeedbackId { get; set; }

    public int CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string Suggestion { get; set; } = string.Empty;
}
