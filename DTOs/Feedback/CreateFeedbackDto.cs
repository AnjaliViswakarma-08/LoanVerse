namespace LoanVerse.DTOs.Feedback;

public class CreateFeedbackDto
{
    public int CustomerId { get; set; }

    public string Suggestion { get; set; } = string.Empty;
}
