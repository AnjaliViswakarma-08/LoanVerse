namespace LoanVerse.DTOs.Customer;

public class CustomerRegistrationDto
{
    public string FullName { get; set; } = string.Empty;

    public DateOnly? DateOfBirth { get; set; }

    public string PanNumber { get; set; } = string.Empty;

    public string? RegisteredEmail { get; set; }

    public string? RegisteredMobile { get; set; }

    public string? ResidentialAddress { get; set; }

    public string Email { get; set; } = string.Empty;

    public string PhoneNumber { get; set; } = string.Empty;
    
    public string Password { get; set; } = string.Empty;
}