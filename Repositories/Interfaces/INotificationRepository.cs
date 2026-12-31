using LoanVerse.Models;

namespace LoanVerse.Repositories.Interfaces;

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(int notificationId);

    Task<Notification?> GetByIdForUpdateAsync(int notificationId);

    Task<List<Notification>> GetByCustomerIdAsync(int customerId);

    Task<List<Notification>> GetUnreadByCustomerIdForUpdateAsync(int customerId);

    Task AddAsync(Notification notification);

    Task SaveChangesAsync();
}
