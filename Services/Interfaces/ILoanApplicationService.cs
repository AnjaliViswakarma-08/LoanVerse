using LoanVerse.DTOs.LoanApplication;

namespace LoanVerse.Services.Interfaces;

public interface ILoanApplicationService
{
    Task<LoanApplicationResponseDto> SubmitApplicationAsync(
        CreateLoanApplicationDto request);

    Task<List<LoanApplicationResponseDto>> GetAllApplicationsAsync();

    Task<LoanApplicationResponseDto?> GetApplicationByIdAsync(int applicationId);

    Task<List<LoanApplicationResponseDto>> GetApplicationsByCustomerIdAsync(
        int customerId);

    Task<LoanApplicationResponseDto?> UpdateApplicationAsync(
        int applicationId,
        UpdateLoanApplicationDto request);

    Task<LoanApplicationStatusDto?> CancelApplicationAsync(int applicationId);

    Task<LoanApplicationStatusDto?> GetApplicationStatusAsync(int applicationId);

    CalculateEmiResponseDto CalculateEmi(CalculateEmiRequestDto request);
}
