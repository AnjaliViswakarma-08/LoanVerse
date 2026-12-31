using LoanVerse.Models;

namespace LoanVerse.Repositories.Interfaces;

public interface IContactUsRepository
{
    Task<List<ContactUs>> GetAllAsync(string? status);

    Task<ContactUs?> GetByIdAsync(int contactId);

    Task<ContactUs?> GetByIdForUpdateAsync(int contactId);

    Task<List<ContactUs>> GetByCustomerIdAsync(int customerId);

    Task AddAsync(ContactUs request);

    Task SaveChangesAsync();
}
