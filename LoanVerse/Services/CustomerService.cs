using AutoMapper;
using LoanVerse.DTOs.Customer;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;

namespace LoanVerse.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;
    private readonly IEmailService _emailService;
    private readonly IMapper _mapper;

    public CustomerService(
        ICustomerRepository customerRepository,
        IEmailService emailService,
        IMapper mapper)
    {
        _customerRepository = customerRepository;
        _emailService = emailService;
        _mapper = mapper;
    }

    public async Task<CustomerResponseDto> RegisterCustomerAsync(
        CustomerRegistrationDto request)
    {
       var email = request.Email.Trim().ToLowerInvariant();
        var panNumber = request.PanNumber.Trim().ToUpperInvariant();

        if (await _customerRepository.EmailExistsAsync(email))
        {
            throw new InvalidOperationException(
                "Email is already registered.");
        }

        if (await _customerRepository.PanNumberExistsAsync(panNumber))
        {
            throw new InvalidOperationException(
                "PAN number is already registered.");
        }

        var customer = _mapper.Map<Customer>(request);

        customer.PanNumber = panNumber;

        var user = _mapper.Map<User>(request);

        user.Email = email;
        user.PasswordHash =
            BCrypt.Net.BCrypt.HashPassword(request.Password);

        customer.User = user;
        user.Customer = customer;

        await _customerRepository.AddCustomerWithUserAsync(
            customer, user);

        var recipientEmail = string.IsNullOrWhiteSpace(customer.RegisteredEmail)
            ? user.Email
            : customer.RegisteredEmail;

        await _emailService.SendNotificationEmailAsync(
            recipientEmail,
            customer.FullName,
            "Welcome to LoanVerse!",
            "Your Account Is Ready",
            "Thank you for registering with LoanVerse. You can now explore active loan products, estimate EMIs, and submit applications online.",
            "Account Active");

        return _mapper.Map<CustomerResponseDto>(customer);
    }

    public async Task<CustomerResponseDto?> GetCustomerByIdAsync(int customerId)
    {
        var customer = await _customerRepository.GetCustomerByIdAsync(customerId);

        if (customer is null)
        {
            return null;
        }

        return _mapper.Map<CustomerResponseDto>(customer);
    }

    public async Task<CustomerProfileDto?> GetCustomerProfileAsync(int customerId)
    {
        var customer = await _customerRepository.GetCustomerWithUserByIdAsync(customerId);

        if (customer is null)
        {
            return null;
        }

        return _mapper.Map<CustomerProfileDto>(customer);
    }

    public async Task<CustomerResponseDto?> UpdateCustomerAsync(
        int customerId,
        UpdateCustomerDto request)
    {
        var customer = await _customerRepository.GetCustomerForUpdateAsync(customerId);

        if (customer is null)
        {
            return null;
        }

        _mapper.Map(request, customer);

        customer.FullName = request.FullName.Trim();
        customer.RegisteredEmail = string.IsNullOrWhiteSpace(request.RegisteredEmail)
            ? null
            : request.RegisteredEmail.Trim().ToLowerInvariant();
        customer.RegisteredMobile = string.IsNullOrWhiteSpace(request.RegisteredMobile)
            ? null
            : request.RegisteredMobile.Trim();
        customer.ResidentialAddress = string.IsNullOrWhiteSpace(request.ResidentialAddress)
            ? null
            : request.ResidentialAddress.Trim();

        if (customer.User is not null)
        {
            customer.User.FullName = customer.FullName;
        }

        await _customerRepository.SaveChangesAsync();

        return _mapper.Map<CustomerResponseDto>(customer);
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        return await _customerRepository.EmailExistsAsync(normalizedEmail);
    }

    public async Task<bool> PanNumberExistsAsync(string panNumber)
    {
        var normalizedPan = panNumber.Trim().ToUpperInvariant();
        return await _customerRepository.PanNumberExistsAsync(normalizedPan);
    }
}
