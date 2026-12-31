namespace LoanVerse.DTOs.LoanOfficer;

public class LoanOfficerDashboardDto
{
    public int OfficerId { get; set; }

    public string OfficerName { get; set; } = string.Empty;

    public string AccountStatus { get; set; } = string.Empty;

    public int TotalAssignedApplications { get; set; }

    public int PendingReviewCount { get; set; }

    public int RecommendedForApprovalCount { get; set; }

    public int RecommendedForRejectionCount { get; set; }

    public int ApprovedCount { get; set; }

    public int RejectedCount { get; set; }
}
