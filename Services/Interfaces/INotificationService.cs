using LoanVerse.DTOs.Notification;

namespace LoanVerse.Services.Interfaces;

public interface INotificationService
{
    Task<NotificationResponseDto> CreateNotificationAsync(CreateNotificationDto request);

    Task<List<NotificationResponseDto>> GetByCustomerIdAsync(int customerId);

    Task<NotificationResponseDto?> GetByIdAsync(int notificationId);

    Task<NotificationResponseDto?> MarkAsReadAsync(int notificationId);

    Task<int> MarkAllAsReadAsync(int customerId);
}
