namespace LoanVerse.DTOs.Notification;

public class NotificationResponseDto
{
    public int NotificationId { get; set; }

    public int ApplicationId { get; set; }

    public int CustomerId { get; set; }

    public string NotificationMessage { get; set; } = string.Empty;

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }
}
