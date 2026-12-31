
using LoanVerse.Data;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LoanVerse.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly AppDbContext _context;

    public CustomerRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        return await _context.Users
            .AnyAsync(u => u.Email == email);
    }

    public async Task<bool> PanNumberExistsAsync(string panNumber)
    {
        return await _context.Customers
            .AnyAsync(c => c.PanNumber == panNumber);
    }

    public async Task AddCustomerWithUserAsync(
        Customer customer,
        User user)
    {
        customer.User = user;
        user.Customer = customer;

        _context.Customers.Add(customer);

        await _context.SaveChangesAsync();
    }

    public async Task<Customer?> GetCustomerByIdAsync(int customerId)
    {
        return await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId);
    }

    public async Task<Customer?> GetCustomerWithUserByIdAsync(int customerId)
    {
        return await _context.Customers
            .Include(c => c.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CustomerId == customerId);
    }

    public async Task<Customer?> GetCustomerForUpdateAsync(int customerId)
    {
        return await _context.Customers
            .Include(c => c.User)
            .FirstOrDefaultAsync(c => c.CustomerId == customerId);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
