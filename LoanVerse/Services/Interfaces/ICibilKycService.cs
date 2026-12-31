using LoanVerse.DTOs.CibilKyc;
using LoanVerse.DTOs.LoanOfficer;

namespace LoanVerse.Services.Interfaces;

public interface ICibilKycService
{
    Task<CibilKycSummaryDto> CheckCibilAsync(CibilCheckRequestDto request);

    Task<List<CibilKycSummaryDto>> GetCustomerCibilHistoryAsync(int customerId);

    Task<CibilKycSummaryDto?> GetApplicationCibilAsync(int applicationId);

    Task<KycStatusResponseDto> VerifyKycAsync(KycVerifyRequestDto request);

    Task<KycStatusResponseDto> GetKycStatusAsync(int applicationId);
}
