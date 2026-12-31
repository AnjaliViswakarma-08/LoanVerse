using LoanVerse.Models;

namespace LoanVerse.Repositories.Interfaces;

public interface ILoanOfficerRepository
{
    Task<List<EmployeeDetails>> GetAllOfficersAsync();

    Task<EmployeeDetails?> GetOfficerByIdAsync(int officerId);

    Task<EmployeeDetails?> GetOfficerForUpdateAsync(int officerId);

    Task<CibilDetails?> GetCibilByApplicationIdForUpdateAsync(int applicationId);

    Task AddCibilAsync(CibilDetails cibilDetails);

    Task SaveChangesAsync();
}
