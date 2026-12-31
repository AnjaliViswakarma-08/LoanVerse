using LoanVerse.Models;

namespace LoanVerse.Repositories.Interfaces;

public interface ICibilKycRepository
{
    Task<CibilDetails?> GetByApplicationIdAsync(int applicationId);

    Task<CibilDetails?> GetByApplicationIdForUpdateAsync(int applicationId);

    Task<List<CibilDetails>> GetByCustomerIdAsync(int customerId);

    Task AddAsync(CibilDetails record);

    Task SaveChangesAsync();
}
