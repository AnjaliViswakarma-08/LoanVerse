namespace LoanVerse.DTOs.ContactUs;

public class CreateContactUsDto
{
    public int ApplicationId { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
}
