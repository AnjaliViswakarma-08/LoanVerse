namespace LoanVerse.Constants;

public static class EmployeeRoles
{
    public const string Admin = "Admin";
    public const string LoanOfficer = "LoanOfficer";
}

public static class EmployeeAccountStatuses
{
    public const string Active = "Active";
    public const string Inactive = "Inactive";

    public static readonly string[] ValidStatuses =
    {
        Active,
        Inactive
    };
}

public static class KycStatuses
{
    public const string Pending = "Pending";
    public const string Verified = "Verified";
    public const string Failed = "Failed";
}
