namespace LoanVerse.DTOs.Customer;

public class CustomerProfileDto
{
    // Customer identity & personal info
    public int CustomerId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public DateOnly? DateOfBirth { get; set; }

    public string PanNumber { get; set; } = string.Empty;

    public string? RegisteredEmail { get; set; }

    public string? RegisteredMobile { get; set; }

    public string? ResidentialAddress { get; set; }

    public DateOnly? CustomerSince { get; set; }

    // Banking summary (from Customer table)
    public string? AccountNumber { get; set; }

    public decimal? AvailableBalance { get; set; }

    public decimal? AverageBalance { get; set; }

    public decimal? AverageMonthlyBalance { get; set; }

    public int? ReturnedPaymentCount { get; set; }

    public decimal? RepaymentRate { get; set; }

    // Linked User account info (never PasswordHash)
    public int? UserId { get; set; }

    public string? Email { get; set; }

    public string? PhoneNumber { get; set; }
}
