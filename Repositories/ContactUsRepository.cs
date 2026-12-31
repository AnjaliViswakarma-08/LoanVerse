using LoanVerse.Data;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LoanVerse.Repositories;

public class ContactUsRepository : IContactUsRepository
{
    private readonly AppDbContext _context;

    public ContactUsRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<ContactUs>> GetAllAsync(string? status)
    {
        var query = _context.ContactUs
            .Include(c => c.LoanApplication)
                .ThenInclude(a => a.Customer)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalized = status.Trim().ToLower();
            query = query.Where(c => c.Status.ToLower() == normalized);
        }

        return await query
            .OrderByDescending(c => c.ContactId)
            .ToListAsync();
    }

    public async Task<ContactUs?> GetByIdAsync(int contactId)
    {
        return await _context.ContactUs
            .Include(c => c.LoanApplication)
                .ThenInclude(a => a.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ContactId == contactId);
    }

    public async Task<ContactUs?> GetByIdForUpdateAsync(int contactId)
    {
        return await _context.ContactUs
            .Include(c => c.LoanApplication)
                .ThenInclude(a => a.Customer)
            .FirstOrDefaultAsync(c => c.ContactId == contactId);
    }

    public async Task<List<ContactUs>> GetByCustomerIdAsync(int customerId)
    {
        return await _context.ContactUs
            .Include(c => c.LoanApplication)
                .ThenInclude(a => a.Customer)
            .AsNoTracking()
            .Where(c => c.LoanApplication.CustomerId == customerId)
            .OrderByDescending(c => c.ContactId)
            .ToListAsync();
    }

    public async Task AddAsync(ContactUs request)
    {
        await _context.ContactUs.AddAsync(request);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
