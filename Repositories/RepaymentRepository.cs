using LoanVerse.Data;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LoanVerse.Repositories;

public class RepaymentRepository : IRepaymentRepository
{
    private readonly AppDbContext _context;

    public RepaymentRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> HasScheduleAsync(int applicationId)
    {
        return await _context.EmiSchedules
            .AnyAsync(e => e.ApplicationId == applicationId);
    }

    public async Task<List<EmiSchedule>> GetScheduleByApplicationIdAsync(int applicationId)
    {
        return await _context.EmiSchedules
            .AsNoTracking()
            .Where(e => e.ApplicationId == applicationId)
            .OrderBy(e => e.InstallmentNumber)
            .ToListAsync();
    }

    public async Task<List<EmiSchedule>> GetScheduleByApplicationIdForUpdateAsync(int applicationId)
    {
        return await _context.EmiSchedules
            .Where(e => e.ApplicationId == applicationId)
            .OrderBy(e => e.InstallmentNumber)
            .ToListAsync();
    }

    public async Task AddEmiSchedulesAsync(IEnumerable<EmiSchedule> schedules)
    {
        await _context.EmiSchedules.AddRangeAsync(schedules);
    }

    public async Task<List<Repayment>> GetRepaymentsByApplicationIdAsync(int applicationId)
    {
        return await _context.Repayments
            .Include(r => r.LoanApplication)
                .ThenInclude(a => a.Customer)
            .AsNoTracking()
            .Where(r => r.ApplicationId == applicationId)
            .OrderByDescending(r => r.RepaymentId)
            .ToListAsync();
    }

    public async Task<Repayment?> GetRepaymentByIdAsync(int repaymentId)
    {
        return await _context.Repayments
            .Include(r => r.LoanApplication)
                .ThenInclude(a => a.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.RepaymentId == repaymentId);
    }

    public async Task<decimal> GetTotalPaidAmountAsync(int applicationId)
    {
        return await _context.Repayments
            .Where(r => r.ApplicationId == applicationId)
            .SumAsync(r => r.RepaymentAmount);
    }

    public async Task<List<EmiSchedule>> GetOverdueInstallmentsAsync(DateOnly asOfDate)
    {
        return await _context.EmiSchedules
            .Include(e => e.LoanApplication)
                .ThenInclude(a => a.Customer)
            .Include(e => e.LoanApplication)
                .ThenInclude(a => a.LoanProduct)
            .AsNoTracking()
            .Where(e => e.Status != "Paid" && e.DueDate < asOfDate)
            .OrderBy(e => e.DueDate)
            .ThenBy(e => e.ApplicationId)
            .ToListAsync();
    }

    public async Task AddRepaymentAsync(Repayment repayment)
    {
        await _context.Repayments.AddAsync(repayment);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
