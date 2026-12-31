using LoanVerse.Data;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LoanVerse.Repositories;

public class CibilKycRepository : ICibilKycRepository
{
    private readonly AppDbContext _context;

    public CibilKycRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<CibilDetails?> GetByApplicationIdAsync(int applicationId)
    {
        return await _context.CibilDetails
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ApplicationId == applicationId);
    }

    public async Task<CibilDetails?> GetByApplicationIdForUpdateAsync(int applicationId)
    {
        return await _context.CibilDetails
            .FirstOrDefaultAsync(c => c.ApplicationId == applicationId);
    }

    public async Task<List<CibilDetails>> GetByCustomerIdAsync(int customerId)
    {
        return await _context.CibilDetails
            .AsNoTracking()
            .Where(c => c.CustomerId == customerId)
            .OrderByDescending(c => c.CibilId)
            .ToListAsync();
    }

    public async Task AddAsync(CibilDetails record)
    {
        await _context.CibilDetails.AddAsync(record);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
