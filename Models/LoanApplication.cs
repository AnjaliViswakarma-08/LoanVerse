namespace LoanVerse.Models;

public class LoanApplication
{
    public int ApplicationId { get; set; }

    public int CustomerId { get; set; }

    public int ProductId { get; set; } 

    public decimal RequestedAmount { get; set; }

    public int TenureMonths { get; set; }

    public string LoanPurpose { get; set; } = string.Empty;

    public decimal MonthlyIncome { get; set; }

    public int? AssignedOfficerId { get; set; }

    public string Status { get; set; } = string.Empty;

    public decimal? SanctionedLoanAmount { get; set; }

    public decimal? OutstandingAmount { get; set; }

    public decimal? EmiAmount { get; set; }

    public DateOnly? NextEmiDate { get; set; }

    public decimal? DecidedAmount { get; set; }

    public string? CustomerDecision { get; set; }

    // Navigation properties
    public Customer Customer { get; set; } = null!;

    public LoanProduct LoanProduct { get; set; } = null!;

    public EmployeeDetails? AssignedOfficer { get; set; }

    public CibilDetails? CibilDetails { get; set; }

    public Disbursement? Disbursement { get; set; }

    public ICollection<EmiSchedule> EmiSchedules { get; set; }
        = new List<EmiSchedule>();

    public ICollection<Repayment> Repayments { get; set; }
        = new List<Repayment>();

    public ICollection<Notification> Notifications { get; set; }
        = new List<Notification>();

    public ICollection<ContactUs> ContactRequests { get; set; }
        = new List<ContactUs>();
}