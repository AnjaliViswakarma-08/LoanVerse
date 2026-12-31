using LoanVerse.DTOs.Repayment;

namespace LoanVerse.Services.Interfaces;

public interface IRepaymentService
{
    Task<List<EmiScheduleItemDto>> GetEmiScheduleAsync(int applicationId);

    Task<List<RepaymentResponseDto>> GetRepaymentHistoryAsync(int applicationId);

    Task<RepaymentResponseDto> RecordRepaymentAsync(RecordRepaymentDto request);

    Task<OutstandingBalanceDto> GetOutstandingBalanceAsync(int applicationId);

    Task<List<OverdueInstallmentDto>> GetOverdueRepaymentsAsync();

    Task<RepaymentResponseDto?> GetRepaymentByIdAsync(int repaymentId);
}
