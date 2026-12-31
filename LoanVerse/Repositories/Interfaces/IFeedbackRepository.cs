using LoanVerse.Models;

namespace LoanVerse.Repositories.Interfaces;

public interface IFeedbackRepository
{
    Task<List<Feedback>> GetAllAsync();

    Task<Feedback?> GetByIdAsync(int feedbackId);

    Task<Feedback?> GetByIdForUpdateAsync(int feedbackId);

    Task<List<Feedback>> GetByCustomerIdAsync(int customerId);

    Task AddAsync(Feedback feedback);

    void Remove(Feedback feedback);

    Task SaveChangesAsync();
}
