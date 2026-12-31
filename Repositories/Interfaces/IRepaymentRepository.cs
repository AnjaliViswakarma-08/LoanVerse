using LoanVerse.Models;

namespace LoanVerse.Repositories.Interfaces;

public interface IRepaymentRepository
{
    Task<bool> HasScheduleAsync(int applicationId);

    Task<List<EmiSchedule>> GetScheduleByApplicationIdAsync(int applicationId);

    Task<List<EmiSchedule>> GetScheduleByApplicationIdForUpdateAsync(int applicationId);

    Task AddEmiSchedulesAsync(IEnumerable<EmiSchedule> schedules);

    Task<List<Repayment>> GetRepaymentsByApplicationIdAsync(int applicationId);

    Task<Repayment?> GetRepaymentByIdAsync(int repaymentId);

    Task<decimal> GetTotalPaidAmountAsync(int applicationId);

    Task<List<EmiSchedule>> GetOverdueInstallmentsAsync(DateOnly asOfDate);

    Task AddRepaymentAsync(Repayment repayment);

    Task SaveChangesAsync();
}
