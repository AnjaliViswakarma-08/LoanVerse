namespace LoanVerse.Models;

public class ContactUs
{
    public int ContactId { get; set; }

    public int ApplicationId { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Status { get; set; } = "Open";

    public LoanApplication LoanApplication { get; set; } = null!;
}