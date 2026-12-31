using LoanVerse.DTOs.Disbursement;

namespace LoanVerse.Services.Interfaces;

public interface IDisbursementService
{
    Task<DisbursementResponseDto> InitiateDisbursementAsync(
        int applicationId,
        InitiateDisbursementDto request);

    Task<DisbursementResponseDto?> GetDisbursementStatusAsync(int applicationId);
}
