using LoanVerse.Models;
using Microsoft.EntityFrameworkCore.Storage;

namespace LoanVerse.Repositories.Interfaces;

public interface IAuthRepository
{
    Task<User?> GetUserByEmailAsync(string email);

    Task<User?> GetUserByEmailForUpdateAsync(string email);

    Task<EmployeeDetails?> GetEmployeeByEmailAsync(string email);

    Task<Otp?> GetLatestOtpForUserForUpdateAsync(int userId);

    Task<IDbContextTransaction> BeginTransactionAsync();

    Task LockUserForOtpAsync(int userId);

    Task AddOtpAsync(Otp otp);

    Task SaveChangesAsync();
}
