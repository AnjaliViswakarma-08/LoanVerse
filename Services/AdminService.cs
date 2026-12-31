using AutoMapper;
using LoanVerse.Constants;
using LoanVerse.DTOs.Admin;
using LoanVerse.DTOs.LoanOfficer;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;

namespace LoanVerse.Services;

public class AdminService : IAdminService
{
    private readonly IAdminRepository _adminRepository;
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly ILoanOfficerRepository _loanOfficerRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IMapper _mapper;

    public AdminService(
        IAdminRepository adminRepository,
        ILoanApplicationRepository loanApplicationRepository,
        ILoanOfficerRepository loanOfficerRepository,
        INotificationRepository notificationRepository,
        IMapper mapper)
    {
        _adminRepository = adminRepository;
        _loanApplicationRepository = loanApplicationRepository;
        _loanOfficerRepository = loanOfficerRepository;
        _notificationRepository = notificationRepository;
        _mapper = mapper;
    }

    public async Task<AdminDashboardDto> GetDashboardAsync()
    {
        return await _adminRepository.GetDashboardAsync();
    }

    public async Task<List<EmployeeResponseDto>> GetAllEmployeesAsync(string? role)
    {
        string? normalizedRole = null;

        if (!string.IsNullOrWhiteSpace(role))
        {
            normalizedRole = NormalizeRole(role);
        }

        var employees = await _adminRepository.GetAllEmployeesAsync(normalizedRole);
        return _mapper.Map<List<EmployeeResponseDto>>(employees);
    }

    public async Task<EmployeeResponseDto?> GetEmployeeByIdAsync(int employeeId)
    {
        var employee = await _adminRepository.GetEmployeeByIdAsync(employeeId);
        return employee is null ? null : _mapper.Map<EmployeeResponseDto>(employee);
    }

    public async Task<EmployeeResponseDto> CreateEmployeeAsync(
        CreateEmployeeDto request)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _adminRepository.EmailExistsAsync(email))
        {
            throw new InvalidOperationException(
                $"An employee with email '{email}' already exists.");
        }

        var employee = _mapper.Map<EmployeeDetails>(request);
        employee.FullName = request.FullName.Trim();
        employee.Email = email;
        employee.Role = NormalizeRole(request.Role);
        employee.AccountStatus = NormalizeStatus(request.AccountStatus);
        employee.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

        await _adminRepository.AddEmployeeAsync(employee);
        await _adminRepository.SaveChangesAsync();

        return _mapper.Map<EmployeeResponseDto>(employee);
    }

    public async Task<EmployeeResponseDto?> UpdateEmployeeAsync(
        int employeeId,
        UpdateEmployeeDto request)
    {
        var employee = await _adminRepository.GetEmployeeForUpdateAsync(employeeId);
        if (employee is null)
        {
            return null;
        }

        var email = request.Email.Trim().ToLowerInvariant();

        if (await _adminRepository.EmailExistsAsync(email, excludeEmployeeId: employeeId))
        {
            throw new InvalidOperationException(
                $"An employee with email '{email}' already exists.");
        }

        employee.FullName = request.FullName.Trim();
        employee.Email = email;
        employee.Role = NormalizeRole(request.Role);

        await _adminRepository.SaveChangesAsync();
        return _mapper.Map<EmployeeResponseDto>(employee);
    }

    public async Task<EmployeeResponseDto?> UpdateEmployeeStatusAsync(
        int employeeId,
        UpdateEmployeeStatusDto request)
    {
        var employee = await _adminRepository.GetEmployeeForUpdateAsync(employeeId);
        if (employee is null)
        {
            return null;
        }

        employee.AccountStatus = NormalizeStatus(request.AccountStatus);
        await _adminRepository.SaveChangesAsync();

        return _mapper.Map<EmployeeResponseDto>(employee);
    }

    public async Task<List<OfficerApplicationDetailDto>> GetAllApplicationsAsync(
        string? status)
    {
        List<LoanApplication> applications;

        if (string.IsNullOrWhiteSpace(status))
        {
            applications = await _loanApplicationRepository.GetAllAsync();
        }
        else
        {
            var normalizedStatus = status.Trim();
            applications = await _loanApplicationRepository
                .GetByStatusesAsync(new[] { normalizedStatus });
        }

        return _mapper.Map<List<OfficerApplicationDetailDto>>(applications);
    }

    public async Task<List<OfficerApplicationDetailDto>> GetPendingApprovalApplicationsAsync()
    {
        var awaitingDecisionStatuses = new[]
        {
            LoanApplicationStatuses.RecommendedForApproval,
            LoanApplicationStatuses.RecommendedForRejection
        };

        var applications = await _loanApplicationRepository
            .GetByStatusesAsync(awaitingDecisionStatuses);

        return _mapper.Map<List<OfficerApplicationDetailDto>>(applications);
    }

    public async Task<OfficerApplicationDetailDto> AssignOfficerAsync(
        int applicationId,
        AssignOfficerDto request)
    {
        var application = await _loanApplicationRepository
            .GetByIdForUpdateAsync(applicationId);

        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {applicationId} was not found.");
        }

        var assignableStatuses = new[]
        {
            LoanApplicationStatuses.Submitted,
            LoanApplicationStatuses.Assigned,
            LoanApplicationStatuses.UnderReview,
            LoanApplicationStatuses.KycVerified
        };

        if (!assignableStatuses.Contains(application.Status))
        {
            throw new InvalidOperationException(
                $"Cannot assign or reassign an officer when application status is '{application.Status}'.");
        }

        var officer = await _loanOfficerRepository.GetOfficerByIdAsync(request.OfficerId);
        if (officer is null)
        {
            throw new KeyNotFoundException(
                $"Loan officer with ID {request.OfficerId} was not found.");
        }

        if (officer.AccountStatus != EmployeeAccountStatuses.Active)
        {
            throw new InvalidOperationException(
                $"Loan officer '{officer.FullName}' is inactive and cannot be assigned.");
        }

        application.AssignedOfficerId = officer.EmployeeId;

        if (application.Status == LoanApplicationStatuses.Submitted)
        {
            application.Status = LoanApplicationStatuses.Assigned;
        }

        await _notificationRepository.AddAsync(new Notification
        {
            ApplicationId = application.ApplicationId,
            NotificationMessage = $"Loan officer {officer.FullName} has been assigned to your {application.LoanProduct.ProductName} application.",
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });

        await _loanApplicationRepository.SaveChangesAsync();

        var updated = await _loanApplicationRepository.GetByIdAsync(applicationId);
        return _mapper.Map<OfficerApplicationDetailDto>(updated!);
    }

    private static string NormalizeRole(string role)
    {
        var trimmed = role.Trim();

        if (trimmed.Equals(EmployeeRoles.Admin, StringComparison.OrdinalIgnoreCase))
        {
            return EmployeeRoles.Admin;
        }

        if (trimmed.Equals(EmployeeRoles.LoanOfficer, StringComparison.OrdinalIgnoreCase))
        {
            return EmployeeRoles.LoanOfficer;
        }

        return trimmed;
    }

    private static string NormalizeStatus(string status)
    {
        return status.Trim().Equals(
            EmployeeAccountStatuses.Active, StringComparison.OrdinalIgnoreCase)
            ? EmployeeAccountStatuses.Active
            : EmployeeAccountStatuses.Inactive;
    }
}
