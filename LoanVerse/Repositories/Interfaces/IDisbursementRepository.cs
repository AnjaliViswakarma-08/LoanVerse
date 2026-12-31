using LoanVerse.Models;

namespace LoanVerse.Repositories.Interfaces;

public interface IDisbursementRepository
{
    Task<Disbursement?> GetByApplicationIdAsync(int applicationId);

    Task AddAsync(Disbursement disbursement);

    Task SaveChangesAsync();
}
