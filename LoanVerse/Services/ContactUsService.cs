using AutoMapper;
using LoanVerse.DTOs.ContactUs;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;
using LoanVerse.Validators;

namespace LoanVerse.Services;

public class ContactUsService : IContactUsService
{
    private readonly IContactUsRepository _contactUsRepository;
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IMapper _mapper;

    public ContactUsService(
        IContactUsRepository contactUsRepository,
        ILoanApplicationRepository loanApplicationRepository,
        ICustomerRepository customerRepository,
        IMapper mapper)
    {
        _contactUsRepository = contactUsRepository;
        _loanApplicationRepository = loanApplicationRepository;
        _customerRepository = customerRepository;
        _mapper = mapper;
    }

    public async Task<ContactUsResponseDto> SubmitRequestAsync(CreateContactUsDto request)
    {
        var application = await _loanApplicationRepository
            .GetByIdAsync(request.ApplicationId);

        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {request.ApplicationId} was not found.");
        }

        var entity = new ContactUs
        {
            ApplicationId = request.ApplicationId,
            Subject = request.Subject.Trim(),
            Description = request.Description.Trim(),
            Status = "Open"
        };

        await _contactUsRepository.AddAsync(entity);
        await _contactUsRepository.SaveChangesAsync();

        var saved = await _contactUsRepository.GetByIdAsync(entity.ContactId);
        return _mapper.Map<ContactUsResponseDto>(saved!);
    }

    public async Task<List<ContactUsResponseDto>> GetAllRequestsAsync(string? status)
    {
        var list = await _contactUsRepository.GetAllAsync(status);
        return _mapper.Map<List<ContactUsResponseDto>>(list);
    }

    public async Task<ContactUsResponseDto?> GetByIdAsync(int contactId)
    {
        var item = await _contactUsRepository.GetByIdAsync(contactId);
        return item is null ? null : _mapper.Map<ContactUsResponseDto>(item);
    }

    public async Task<List<ContactUsResponseDto>> GetByCustomerIdAsync(int customerId)
    {
        var customer = await _customerRepository.GetCustomerByIdAsync(customerId);
        if (customer is null)
        {
            throw new KeyNotFoundException(
                $"Customer with ID {customerId} was not found.");
        }

        var list = await _contactUsRepository.GetByCustomerIdAsync(customerId);
        return _mapper.Map<List<ContactUsResponseDto>>(list);
    }

    public async Task<ContactUsResponseDto?> UpdateStatusAsync(
        int contactId,
        UpdateContactUsStatusDto request)
    {
        var item = await _contactUsRepository.GetByIdForUpdateAsync(contactId);
        if (item is null)
        {
            return null;
        }

        var normalized = UpdateContactUsStatusValidator.ValidStatuses
            .First(s => s.Equals(request.Status.Trim(), StringComparison.OrdinalIgnoreCase));

        item.Status = normalized;
        await _contactUsRepository.SaveChangesAsync();

        return _mapper.Map<ContactUsResponseDto>(item);
    }
}
