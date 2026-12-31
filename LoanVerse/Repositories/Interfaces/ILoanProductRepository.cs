using LoanVerse.Models;

namespace LoanVerse.Repositories.Interfaces;

public interface ILoanProductRepository
{
    Task<List<LoanProduct>> GetAllAsync();

    Task<List<LoanProduct>> GetAvailableAsync();

    Task<LoanProduct?> GetByIdAsync(int productId);

    Task<LoanProduct?> GetByIdForUpdateAsync(int productId);

    Task<bool> ProductNameExistsAsync(string productName, int? excludeProductId = null);

    Task AddAsync(LoanProduct product);

    Task SaveChangesAsync();
}
