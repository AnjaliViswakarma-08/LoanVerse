using LoanVerse.Constants;
using LoanVerse.Data;
using LoanVerse.DTOs.Admin;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LoanVerse.Repositories;

public class AdminRepository : IAdminRepository
{
    private readonly AppDbContext _context;

    public AdminRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AdminDashboardDto> GetDashboardAsync()
    {
        var pendingStatuses = new[]
        {
            LoanApplicationStatuses.Submitted,
            LoanApplicationStatuses.Assigned,
            LoanApplicationStatuses.UnderReview,
            LoanApplicationStatuses.KycVerified,
            LoanApplicationStatuses.RecommendedForApproval,
            LoanApplicationStatuses.RecommendedForRejection
        };

        var awaitingDecisionStatuses = new[]
        {
            LoanApplicationStatuses.RecommendedForApproval,
            LoanApplicationStatuses.RecommendedForRejection
        };

        var approvedStatuses = new[]
        {
            LoanApplicationStatuses.Approved,
            LoanApplicationStatuses.OfferAccepted,
            LoanApplicationStatuses.Disbursed,
            LoanApplicationStatuses.Closed
        };

        var rejectedStatuses = new[]
        {
            LoanApplicationStatuses.Rejected,
            LoanApplicationStatuses.OfferRejected
        };

        var disbursedStatuses = new[]
        {
            LoanApplicationStatuses.Disbursed,
            LoanApplicationStatuses.Closed
        };

        var totalCustomers = await _context.Customers.CountAsync();
        var totalApplications = await _context.LoanApplications.CountAsync();

        var pendingApplications = await _context.LoanApplications
            .CountAsync(a => pendingStatuses.Contains(a.Status));

        var awaitingDecision = await _context.LoanApplications
            .CountAsync(a => awaitingDecisionStatuses.Contains(a.Status));

        var approvedApplications = await _context.LoanApplications
            .CountAsync(a => approvedStatuses.Contains(a.Status));

        var rejectedApplications = await _context.LoanApplications
            .CountAsync(a => rejectedStatuses.Contains(a.Status));

        var totalDisbursedAmount = await _context.LoanApplications
            .Where(a => disbursedStatuses.Contains(a.Status))
            .SumAsync(a => a.SanctionedLoanAmount ?? 0m);

        var activeLoanOfficers = await _context.EmployeeDetails
            .CountAsync(e =>
                e.Role == EmployeeRoles.LoanOfficer &&
                e.AccountStatus == EmployeeAccountStatuses.Active);

        return new AdminDashboardDto
        {
            TotalCustomers = totalCustomers,
            TotalLoanApplications = totalApplications,
            PendingApplications = pendingApplications,
            AwaitingAdminDecisionCount = awaitingDecision,
            ApprovedApplications = approvedApplications,
            RejectedApplications = rejectedApplications,
            TotalDisbursedAmount = totalDisbursedAmount,
            ActiveLoanOfficers = activeLoanOfficers
        };
    }

    public async Task<List<EmployeeDetails>> GetAllEmployeesAsync(string? role)
    {
        var query = _context.EmployeeDetails.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(role))
        {
            query = query.Where(e => e.Role == role);
        }

        return await query
            .OrderBy(e => e.EmployeeId)
            .ToListAsync();
    }

    public async Task<EmployeeDetails?> GetEmployeeByIdAsync(int employeeId)
    {
        return await _context.EmployeeDetails
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EmployeeId == employeeId);
    }

    public async Task<EmployeeDetails?> GetEmployeeForUpdateAsync(int employeeId)
    {
        return await _context.EmployeeDetails
            .FirstOrDefaultAsync(e => e.EmployeeId == employeeId);
    }

    public async Task<bool> EmailExistsAsync(
        string email,
        int? excludeEmployeeId = null)
    {
        var normalizedEmail = email.ToLower();

        return await _context.EmployeeDetails
            .AnyAsync(e =>
                e.Email.ToLower() == normalizedEmail &&
                (!excludeEmployeeId.HasValue || e.EmployeeId != excludeEmployeeId.Value));
    }

    public async Task AddEmployeeAsync(EmployeeDetails employee)
    {
        await _context.EmployeeDetails.AddAsync(employee);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
