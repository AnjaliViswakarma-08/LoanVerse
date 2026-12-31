namespace LoanVerse.DTOs.ContactUs;

public class ContactUsResponseDto
{
    public int ContactId { get; set; }

    public int ApplicationId { get; set; }

    public int CustomerId { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;
}
