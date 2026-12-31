using LoanVerse.Constants;
using LoanVerse.Data;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LoanVerse.Repositories;

public class LoanApplicationRepository : ILoanApplicationRepository
{
    private readonly AppDbContext _context;

    public LoanApplicationRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<LoanApplication>> GetAllAsync()
    {
        return await _context.LoanApplications
            .Include(a => a.Customer)
            .Include(a => a.LoanProduct)
            .Include(a => a.AssignedOfficer)
            .AsNoTracking()
            .OrderByDescending(a => a.ApplicationId)
            .ToListAsync();
    }

    public async Task<LoanApplication?> GetByIdAsync(int applicationId)
    {
        return await _context.LoanApplications
            .Include(a => a.Customer)
            .Include(a => a.LoanProduct)
            .Include(a => a.AssignedOfficer)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.ApplicationId == applicationId);
    }

    public async Task<LoanApplication?> GetByIdForUpdateAsync(int applicationId)
    {
        return await _context.LoanApplications
            .Include(a => a.Customer)
            .Include(a => a.LoanProduct)
            .Include(a => a.AssignedOfficer)
            .FirstOrDefaultAsync(a => a.ApplicationId == applicationId);
    }

    public async Task<List<LoanApplication>> GetByCustomerIdAsync(int customerId)
    {
        return await _context.LoanApplications
            .Include(a => a.Customer)
            .Include(a => a.LoanProduct)
            .Include(a => a.AssignedOfficer)
            .AsNoTracking()
            .Where(a => a.CustomerId == customerId)
            .OrderByDescending(a => a.ApplicationId)
            .ToListAsync();
    }

    public async Task<bool> HasActiveApplicationForProductAsync(
        int customerId,
        int productId,
        int? excludeApplicationId = null)
    {
        return await _context.LoanApplications
            .AnyAsync(a =>
                a.CustomerId == customerId &&
                a.ProductId == productId &&
                !LoanApplicationStatuses.TerminalStatuses.Contains(a.Status) &&
                (!excludeApplicationId.HasValue || a.ApplicationId != excludeApplicationId.Value));
    }

    public async Task AddAsync(LoanApplication application)
    {
        await _context.LoanApplications.AddAsync(application);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
