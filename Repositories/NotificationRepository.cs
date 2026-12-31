using LoanVerse.Data;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LoanVerse.Repositories;

public class NotificationRepository : INotificationRepository
{
    private readonly AppDbContext _context;

    public NotificationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Notification?> GetByIdAsync(int notificationId)
    {
        return await _context.Notifications
            .Include(n => n.LoanApplication)
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId);
    }

    public async Task<Notification?> GetByIdForUpdateAsync(int notificationId)
    {
        return await _context.Notifications
            .Include(n => n.LoanApplication)
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId);
    }

    public async Task<List<Notification>> GetByCustomerIdAsync(int customerId)
    {
        return await _context.Notifications
            .Include(n => n.LoanApplication)
            .AsNoTracking()
            .Where(n => n.LoanApplication.CustomerId == customerId)
            .OrderByDescending(n => n.NotificationId)
            .ToListAsync();
    }

    public async Task<List<Notification>> GetUnreadByCustomerIdForUpdateAsync(int customerId)
    {
        return await _context.Notifications
            .Include(n => n.LoanApplication)
            .Where(n => n.LoanApplication.CustomerId == customerId && !n.IsRead)
            .ToListAsync();
    }

    public async Task AddAsync(Notification notification)
    {
        await _context.Notifications.AddAsync(notification);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
