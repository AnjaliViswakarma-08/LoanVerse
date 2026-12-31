using LoanVerse.DTOs.Feedback;

namespace LoanVerse.Services.Interfaces;

public interface IFeedbackService
{
    Task<FeedbackResponseDto> SubmitFeedbackAsync(CreateFeedbackDto request);

    Task<List<FeedbackResponseDto>> GetAllFeedbackAsync();

    Task<FeedbackResponseDto?> GetFeedbackByIdAsync(int feedbackId);

    Task<List<FeedbackResponseDto>> GetFeedbackByCustomerIdAsync(int customerId);

    Task<bool> DeleteFeedbackAsync(int feedbackId);
}
