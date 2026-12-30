namespace LoanVerse.Models;

public class Otp
{
    public int OtpId { get; set; }

    public int UserId { get; set; }

    public string OtpCode { get; set; } = string.Empty;

    public DateTime GeneratedAt { get; set; }

    public DateTime? LockedUntil { get; set; }

    public int FailedAttempts { get; set; }

    public User User { get; set; } = null!;
}