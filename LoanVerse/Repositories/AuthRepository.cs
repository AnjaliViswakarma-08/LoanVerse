using LoanVerse.Data;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace LoanVerse.Repositories;

public class AuthRepository : IAuthRepository
{
    private readonly AppDbContext _context;

    public AuthRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetUserByEmailAsync(string email)
    {
        var normalized = email.Trim().ToLower();
        return await _context.Users
            .Include(u => u.Customer)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalized);
    }

    public async Task<User?> GetUserByEmailForUpdateAsync(string email)
    {
        var normalized = email.Trim().ToLower();
        return await _context.Users
            .Include(u => u.Customer)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == normalized);
    }

    public async Task<EmployeeDetails?> GetEmployeeByEmailAsync(string email)
    {
        var normalized = email.Trim().ToLower();
        return await _context.EmployeeDetails
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Email.ToLower() == normalized);
    }

    public async Task<Otp?> GetLatestOtpForUserForUpdateAsync(int userId)
    {
        return await _context.Otps
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.OtpId)
            .FirstOrDefaultAsync();
    }

    public async Task<IDbContextTransaction> BeginTransactionAsync()
    {
        return await _context.Database.BeginTransactionAsync();
    }

    public async Task LockUserForOtpAsync(int userId)
    {
        await _context.Database
            .SqlQuery<int>($"SELECT user_id AS \"Value\" FROM users WHERE user_id = {userId} FOR UPDATE")
            .ToListAsync();
    }

    public async Task AddOtpAsync(Otp otp)
    {
        await _context.Otps.AddAsync(otp);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
