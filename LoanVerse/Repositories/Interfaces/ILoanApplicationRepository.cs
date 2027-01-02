using LoanVerse.Models;

namespace LoanVerse.Repositories.Interfaces;

public interface ILoanApplicationRepository
{
    Task<List<LoanApplication>> GetAllAsync();

    Task<LoanApplication?> GetByIdAsync(int applicationId);

    Task<LoanApplication?> GetByIdForUpdateAsync(int applicationId);

    Task<List<LoanApplication>> GetByCustomerIdAsync(int customerId);

    Task<List<LoanApplication>> GetByAssignedOfficerIdAsync(int officerId);

    Task<List<LoanApplication>> GetPendingAsync();

    Task<List<LoanApplication>> GetByStatusesAsync(string[] statuses);

    Task<bool> HasActiveApplicationForProductAsync(
        int customerId,
        int productId,
        int? excludeApplicationId = null);

    Task<bool> TryClaimApplicationAsync(int applicationId, int officerId);

    Task AddAsync(LoanApplication application);

    Task SaveChangesAsync();
}
