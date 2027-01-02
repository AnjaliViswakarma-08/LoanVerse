using LoanVerse.DTOs.LoanOfficer;

namespace LoanVerse.Services.Interfaces;

public interface ILoanOfficerService
{
    Task<List<LoanOfficerResponseDto>> GetAllOfficersAsync();

    Task<LoanOfficerResponseDto?> GetOfficerByIdAsync(int officerId);

    Task<List<OfficerApplicationDetailDto>> GetAssignedApplicationsAsync(int officerId);

    Task<LoanOfficerDashboardDto> GetOfficerDashboardAsync(int officerId);

    Task<LoanOfficerResponseDto?> UpdateOfficerStatusAsync(
        int officerId,
        UpdateOfficerStatusDto request);

    Task<List<OfficerApplicationDetailDto>> GetPendingApplicationsAsync();

    Task<OfficerApplicationDetailDto?> GetApplicationDetailAsync(int applicationId);

    Task<OfficerApplicationDetailDto> AssignApplicationAsync(
        int applicationId,
        AssignOfficerDto request,
        bool allowReassign = true);

    Task<ReviewActionResponseDto> SubmitReviewAsync(
        int applicationId,
        SubmitReviewDto request);

    Task<CibilKycSummaryDto> VerifyKycAsync(
        int applicationId,
        VerifyKycDto request);

    Task<CibilKycSummaryDto> CheckCibilAsync(
        int applicationId,
        CheckCibilDto request);

    Task<ReviewActionResponseDto> SubmitRecommendationAsync(
        int applicationId,
        SubmitRecommendationDto request);
}
