using LoanVerse.Data;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LoanVerse.Repositories;

public class FeedbackRepository : IFeedbackRepository
{
    private readonly AppDbContext _context;

    public FeedbackRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<Feedback>> GetAllAsync()
    {
        return await _context.Feedbacks
            .Include(f => f.Customer)
            .AsNoTracking()
            .OrderByDescending(f => f.FeedbackId)
            .ToListAsync();
    }

    public async Task<Feedback?> GetByIdAsync(int feedbackId)
    {
        return await _context.Feedbacks
            .Include(f => f.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.FeedbackId == feedbackId);
    }

    public async Task<Feedback?> GetByIdForUpdateAsync(int feedbackId)
    {
        return await _context.Feedbacks
            .FirstOrDefaultAsync(f => f.FeedbackId == feedbackId);
    }

    public async Task<List<Feedback>> GetByCustomerIdAsync(int customerId)
    {
        return await _context.Feedbacks
            .Include(f => f.Customer)
            .AsNoTracking()
            .Where(f => f.CustomerId == customerId)
            .OrderByDescending(f => f.FeedbackId)
            .ToListAsync();
    }

    public async Task AddAsync(Feedback feedback)
    {
        await _context.Feedbacks.AddAsync(feedback);
    }

    public void Remove(Feedback feedback)
    {
        _context.Feedbacks.Remove(feedback);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
