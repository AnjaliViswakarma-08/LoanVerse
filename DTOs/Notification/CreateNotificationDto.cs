namespace LoanVerse.DTOs.Notification;

public class CreateNotificationDto
{
    public int ApplicationId { get; set; }

    public string NotificationMessage { get; set; } = string.Empty;
}
