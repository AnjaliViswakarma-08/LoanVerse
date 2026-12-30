namespace LoanVerse.Models;

public class Feedback
{
    public int FeedbackId { get; set; }

    public int CustomerId { get; set; }

    public string Suggestion { get; set; } = string.Empty;

    public Customer Customer { get; set; } = null!;
}