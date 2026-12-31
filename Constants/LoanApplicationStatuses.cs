namespace LoanVerse.Constants;

public static class LoanApplicationStatuses
{
    public const string Submitted = "Submitted";
    public const string Assigned = "Assigned";
    public const string UnderReview = "UnderReview";
    public const string KycVerified = "KycVerified";
    public const string RecommendedForApproval = "RecommendedForApproval";
    public const string RecommendedForRejection = "RecommendedForRejection";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string OfferAccepted = "OfferAccepted";
    public const string OfferRejected = "OfferRejected";
    public const string Disbursed = "Disbursed";
    public const string Closed = "Closed";
    public const string Cancelled = "Cancelled";

    // Applications in these statuses no longer block a new application for the same product.
    public static readonly string[] TerminalStatuses =
    {
        Cancelled,
        Rejected,
        OfferRejected,
        Closed
    };

    // Customers may cancel applications only in these early workflow stages.
    public static readonly string[] CancellableStatuses =
    {
        Submitted,
        Assigned,
        UnderReview
    };
}
