
using LoanVerse.Models;

namespace LoanVerse.Repositories.Interfaces;

public interface ICustomerRepository
{
    Task<bool> EmailExistsAsync(string email);

    Task<bool> PanNumberExistsAsync(string panNumber);

    Task AddCustomerWithUserAsync(Customer customer, User user);

    Task<Customer?> GetCustomerByIdAsync(int customerId);

    Task<Customer?> GetCustomerWithUserByIdAsync(int customerId);

    Task<Customer?> GetCustomerForUpdateAsync(int customerId);

    Task SaveChangesAsync();
}
