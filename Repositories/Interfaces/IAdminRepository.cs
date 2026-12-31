using LoanVerse.DTOs.Admin;
using LoanVerse.Models;

namespace LoanVerse.Repositories.Interfaces;

public interface IAdminRepository
{
    Task<AdminDashboardDto> GetDashboardAsync();

    Task<List<EmployeeDetails>> GetAllEmployeesAsync(string? role);

    Task<EmployeeDetails?> GetEmployeeByIdAsync(int employeeId);

    Task<EmployeeDetails?> GetEmployeeForUpdateAsync(int employeeId);

    Task<bool> EmailExistsAsync(string email, int? excludeEmployeeId = null);

    Task AddEmployeeAsync(EmployeeDetails employee);

    Task SaveChangesAsync();
}
