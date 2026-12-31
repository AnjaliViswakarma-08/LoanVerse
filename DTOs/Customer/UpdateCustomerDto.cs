namespace LoanVerse.DTOs.Customer;

public class UpdateCustomerDto
{
    public string FullName { get; set; } = string.Empty;

    public DateOnly? DateOfBirth { get; set; }

    public string? RegisteredEmail { get; set; }

    public string? RegisteredMobile { get; set; }

    public string? ResidentialAddress { get; set; }
}
