using LoanVerse.Constants;
using LoanVerse.Data;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LoanVerse.Repositories;

public class LoanOfficerRepository : ILoanOfficerRepository
{
    private readonly AppDbContext _context;

    public LoanOfficerRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<EmployeeDetails>> GetAllOfficersAsync()
    {
        return await _context.EmployeeDetails
            .AsNoTracking()
            .Where(e => e.Role == EmployeeRoles.LoanOfficer)
            .OrderBy(e => e.EmployeeId)
            .ToListAsync();
    }

    public async Task<EmployeeDetails?> GetOfficerByIdAsync(int officerId)
    {
        return await _context.EmployeeDetails
            .AsNoTracking()
            .FirstOrDefaultAsync(e =>
                e.EmployeeId == officerId &&
                e.Role == EmployeeRoles.LoanOfficer);
    }

    public async Task<EmployeeDetails?> GetOfficerForUpdateAsync(int officerId)
    {
        return await _context.EmployeeDetails
            .FirstOrDefaultAsync(e =>
                e.EmployeeId == officerId &&
                e.Role == EmployeeRoles.LoanOfficer);
    }

    public async Task<CibilDetails?> GetCibilByApplicationIdForUpdateAsync(int applicationId)
    {
        return await _context.CibilDetails
            .FirstOrDefaultAsync(c => c.ApplicationId == applicationId);
    }

    public async Task AddCibilAsync(CibilDetails cibilDetails)
    {
        await _context.CibilDetails.AddAsync(cibilDetails);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
