namespace LoanVerse.Models;

public class Notification
{
    public int NotificationId { get; set; }

    public int ApplicationId { get; set; }

    public string NotificationMessage { get; set; } = string.Empty;

    public bool IsRead { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public LoanApplication LoanApplication { get; set; } = null!;
}