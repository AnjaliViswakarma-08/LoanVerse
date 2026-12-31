using LoanVerse.DTOs.LoanApproval;

namespace LoanVerse.Services.Interfaces;

public interface ILoanApprovalService
{
    Task<LoanApprovalResponseDto> ApproveApplicationAsync(
        int applicationId,
        ApproveLoanDto request);

    Task<LoanApprovalResponseDto> RejectApplicationAsync(
        int applicationId,
        RejectLoanDto request);

    Task<LoanApprovalResponseDto?> GetApprovalDetailsAsync(int applicationId);

    Task<LoanApprovalResponseDto> SubmitCustomerDecisionAsync(
        int applicationId,
        CustomerDecisionDto request);
}
