namespace LoanVerse.DTOs.ContactUs;

public class UpdateContactUsStatusDto
{
    // Allowed values: "Open", "InProgress", "Resolved", "Closed"
    public string Status { get; set; } = string.Empty;
}
