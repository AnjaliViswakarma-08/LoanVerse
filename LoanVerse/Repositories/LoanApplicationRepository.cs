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
            .Include(a => a.CibilDetails)
            .AsNoTracking()
            .OrderByDescending(a => a.ApplicationId)
            .ToListAsync();
    }

    public async Task<LoanApplication?> GetByIdAsync(int applicationId)
    {
        return await _context.LoanApplications
            .Include(a => a.Customer)
                .ThenInclude(c => c.User)
            .Include(a => a.LoanProduct)
            .Include(a => a.AssignedOfficer)
            .Include(a => a.CibilDetails)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.ApplicationId == applicationId);
    }

    public async Task<LoanApplication?> GetByIdForUpdateAsync(int applicationId)
    {
        return await _context.LoanApplications
            .Include(a => a.Customer)
                .ThenInclude(c => c.User)
            .Include(a => a.LoanProduct)
            .Include(a => a.AssignedOfficer)
            .Include(a => a.CibilDetails)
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

    public async Task<List<LoanApplication>> GetByAssignedOfficerIdAsync(int officerId)
    {
        return await _context.LoanApplications
            .Include(a => a.Customer)
            .Include(a => a.LoanProduct)
            .Include(a => a.AssignedOfficer)
            .Include(a => a.CibilDetails)
            .AsNoTracking()
            .Where(a => a.AssignedOfficerId == officerId)
            .OrderByDescending(a => a.ApplicationId)
            .ToListAsync();
    }

    public async Task<List<LoanApplication>> GetPendingAsync()
    {
        var pendingStatuses = new[]
        {
            LoanApplicationStatuses.Submitted,
            LoanApplicationStatuses.Assigned,
            LoanApplicationStatuses.UnderReview,
            LoanApplicationStatuses.KycVerified
        };

        return await _context.LoanApplications
            .Include(a => a.Customer)
            .Include(a => a.LoanProduct)
            .Include(a => a.AssignedOfficer)
            .Include(a => a.CibilDetails)
            .AsNoTracking()
            .Where(a => pendingStatuses.Contains(a.Status))
            .OrderByDescending(a => a.ApplicationId)
            .ToListAsync();
    }

    public async Task<List<LoanApplication>> GetByStatusesAsync(string[] statuses)
    {
        var normalizedStatuses = statuses
            .Select(s => s.ToLower())
            .ToArray();

        return await _context.LoanApplications
            .Include(a => a.Customer)
            .Include(a => a.LoanProduct)
            .Include(a => a.AssignedOfficer)
            .Include(a => a.CibilDetails)
            .AsNoTracking()
            .Where(a => normalizedStatuses.Contains(a.Status.ToLower()))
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

    public async Task<bool> TryClaimApplicationAsync(int applicationId, int officerId)
    {
        var affected = await _context.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE loan_application
            SET assigned_officer_id = {officerId}, status = {LoanApplicationStatuses.Assigned}
            WHERE application_id = {applicationId}
              AND status = {LoanApplicationStatuses.Submitted}
              AND assigned_officer_id IS NULL
            """);

        return affected == 1;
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
