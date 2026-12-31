using LoanVerse.DTOs.Admin;
using LoanVerse.DTOs.LoanOfficer;

namespace LoanVerse.Services.Interfaces;

public interface IAdminService
{
    Task<AdminDashboardDto> GetDashboardAsync();

    Task<List<EmployeeResponseDto>> GetAllEmployeesAsync(string? role);

    Task<EmployeeResponseDto?> GetEmployeeByIdAsync(int employeeId);

    Task<EmployeeResponseDto> CreateEmployeeAsync(CreateEmployeeDto request);

    Task<EmployeeResponseDto?> UpdateEmployeeAsync(
        int employeeId,
        UpdateEmployeeDto request);

    Task<EmployeeResponseDto?> UpdateEmployeeStatusAsync(
        int employeeId,
        UpdateEmployeeStatusDto request);

    Task<List<OfficerApplicationDetailDto>> GetAllApplicationsAsync(string? status);

    Task<List<OfficerApplicationDetailDto>> GetPendingApprovalApplicationsAsync();

    Task<OfficerApplicationDetailDto> AssignOfficerAsync(
        int applicationId,
        AssignOfficerDto request);
}
