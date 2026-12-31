namespace LoanVerse.DTOs.Admin;

public class AdminDashboardDto
{
    public int TotalCustomers { get; set; }

    public int TotalLoanApplications { get; set; }

    public int PendingApplications { get; set; }

    public int AwaitingAdminDecisionCount { get; set; }

    public int ApprovedApplications { get; set; }

    public int RejectedApplications { get; set; }

    public decimal TotalDisbursedAmount { get; set; }

    public int ActiveLoanOfficers { get; set; }
}
