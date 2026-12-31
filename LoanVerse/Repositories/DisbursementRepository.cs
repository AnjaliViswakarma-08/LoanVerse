using LoanVerse.Data;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LoanVerse.Repositories;

public class DisbursementRepository : IDisbursementRepository
{
    private readonly AppDbContext _context;

    public DisbursementRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Disbursement?> GetByApplicationIdAsync(int applicationId)
    {
        return await _context.Disbursements
            .Include(d => d.LoanApplication)
                .ThenInclude(a => a.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.ApplicationId == applicationId);
    }

    public async Task AddAsync(Disbursement disbursement)
    {
        await _context.Disbursements.AddAsync(disbursement);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
