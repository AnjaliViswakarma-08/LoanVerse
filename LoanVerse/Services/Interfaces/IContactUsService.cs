using LoanVerse.DTOs.ContactUs;

namespace LoanVerse.Services.Interfaces;

public interface IContactUsService
{
    Task<ContactUsResponseDto> SubmitRequestAsync(CreateContactUsDto request);

    Task<List<ContactUsResponseDto>> GetAllRequestsAsync(string? status);

    Task<ContactUsResponseDto?> GetByIdAsync(int contactId);

    Task<List<ContactUsResponseDto>> GetByCustomerIdAsync(int customerId);

    Task<ContactUsResponseDto?> UpdateStatusAsync(
        int contactId,
        UpdateContactUsStatusDto request);
}
