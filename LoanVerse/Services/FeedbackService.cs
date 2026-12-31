using AutoMapper;
using LoanVerse.DTOs.Feedback;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;

namespace LoanVerse.Services;

public class FeedbackService : IFeedbackService
{
    private readonly IFeedbackRepository _feedbackRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IMapper _mapper;

    public FeedbackService(
        IFeedbackRepository feedbackRepository,
        ICustomerRepository customerRepository,
        IMapper mapper)
    {
        _feedbackRepository = feedbackRepository;
        _customerRepository = customerRepository;
        _mapper = mapper;
    }

    public async Task<FeedbackResponseDto> SubmitFeedbackAsync(CreateFeedbackDto request)
    {
        var customer = await _customerRepository.GetCustomerByIdAsync(request.CustomerId);
        if (customer is null)
        {
            throw new KeyNotFoundException(
                $"Customer with ID {request.CustomerId} was not found.");
        }

        var feedback = new Feedback
        {
            CustomerId = request.CustomerId,
            Suggestion = request.Suggestion.Trim()
        };

        await _feedbackRepository.AddAsync(feedback);
        await _feedbackRepository.SaveChangesAsync();

        var saved = await _feedbackRepository.GetByIdAsync(feedback.FeedbackId);
        return _mapper.Map<FeedbackResponseDto>(saved!);
    }

    public async Task<List<FeedbackResponseDto>> GetAllFeedbackAsync()
    {
        var list = await _feedbackRepository.GetAllAsync();
        return _mapper.Map<List<FeedbackResponseDto>>(list);
    }

    public async Task<FeedbackResponseDto?> GetFeedbackByIdAsync(int feedbackId)
    {
        var item = await _feedbackRepository.GetByIdAsync(feedbackId);
        return item is null ? null : _mapper.Map<FeedbackResponseDto>(item);
    }

    public async Task<List<FeedbackResponseDto>> GetFeedbackByCustomerIdAsync(int customerId)
    {
        var customer = await _customerRepository.GetCustomerByIdAsync(customerId);
        if (customer is null)
        {
            throw new KeyNotFoundException(
                $"Customer with ID {customerId} was not found.");
        }

        var list = await _feedbackRepository.GetByCustomerIdAsync(customerId);
        return _mapper.Map<List<FeedbackResponseDto>>(list);
    }

    public async Task<bool> DeleteFeedbackAsync(int feedbackId)
    {
        var item = await _feedbackRepository.GetByIdForUpdateAsync(feedbackId);
        if (item is null)
        {
            return false;
        }

        _feedbackRepository.Remove(item);
        await _feedbackRepository.SaveChangesAsync();
        return true;
    }
}
