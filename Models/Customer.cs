namespace LoanVerse.Models;

public class Customer
{
    public int CustomerId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public DateOnly? DateOfBirth { get; set; }

    public string PanNumber { get; set; } = string.Empty;

    public string? RegisteredEmail { get; set; }

    public string? RegisteredMobile { get; set; }

    public string? ResidentialAddress { get; set; }

    public DateOnly? CustomerSince { get; set; }

    public string? AccountNumber { get; set; }

    public decimal? AvailableBalance { get; set; }

    public decimal? AverageBalance { get; set; }

    public decimal? AverageMonthlyBalance { get; set; }

    public int? ReturnedPaymentCount { get; set; }

    public decimal? RepaymentRate { get; set; }

    // Navigation properties
    public User? User { get; set; }

    public ICollection<LoanApplication> LoanApplications { get; set; }
        = new List<LoanApplication>();

    public ICollection<Feedback> Feedbacks { get; set; }
        = new List<Feedback>();

    public ICollection<CibilDetails> CibilRecords { get; set; }
        = new List<CibilDetails>();
}