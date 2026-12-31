
namespace LoanVerse.DTOs.Customer;

public class CustomerResponseDto
{
    public int CustomerId { get; set; }
    
    public string FullName { get; set; } = string.Empty;

    public string PanNumber { get; set; } = string.Empty;

    public string? RegisteredEmail { get; set; }

    public string? RegisteredMobile { get; set; }

    public string? ResidentialAddress { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public DateOnly? CustomerSince { get; set; }
}
