namespace LoanVerse.Settings;

public class RateLimitRuleOptions
{
    public int PermitLimit { get; set; }

    public int WindowSeconds { get; set; }

    // Used only by sliding-window policies.
    public int SegmentsPerWindow { get; set; } = 4;
}

public class RateLimitingSettings
{
    public const string SectionName = "RateLimiting";

    public bool Enabled { get; set; } = true;

    public RateLimitRuleOptions CustomerLogin { get; set; } = new()
    {
        PermitLimit = 10,
        WindowSeconds = 60,
        SegmentsPerWindow = 4
    };

    public RateLimitRuleOptions EmployeeLogin { get; set; } = new()
    {
        PermitLimit = 10,
        WindowSeconds = 60,
        SegmentsPerWindow = 4
    };

    public RateLimitRuleOptions ForgotPassword { get; set; } = new()
    {
        PermitLimit = 3,
        WindowSeconds = 300
    };

    public RateLimitRuleOptions VerifyOtp { get; set; } = new()
    {
        PermitLimit = 5,
        WindowSeconds = 300
    };

    public RateLimitRuleOptions ResetPassword { get; set; } = new()
    {
        PermitLimit = 5,
        WindowSeconds = 300
    };

    public RateLimitRuleOptions CustomerRegister { get; set; } = new()
    {
        PermitLimit = 5,
        WindowSeconds = 300
    };

    public RateLimitRuleOptions CheckEmail { get; set; } = new()
    {
        PermitLimit = 30,
        WindowSeconds = 60,
        SegmentsPerWindow = 4
    };

    public RateLimitRuleOptions CheckPan { get; set; } = new()
    {
        PermitLimit = 30,
        WindowSeconds = 60,
        SegmentsPerWindow = 4
    };

    public RateLimitRuleOptions GeneralAuthenticated { get; set; } = new()
    {
        PermitLimit = 120,
        WindowSeconds = 60,
        SegmentsPerWindow = 4
    };

    public RateLimitRuleOptions GeneralAnonymous { get; set; } = new()
    {
        PermitLimit = 60,
        WindowSeconds = 60,
        SegmentsPerWindow = 4
    };
}
