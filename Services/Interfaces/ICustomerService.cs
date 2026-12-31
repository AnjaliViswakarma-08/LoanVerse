
using LoanVerse.DTOs.Customer;

namespace LoanVerse.Services.Interfaces;

public interface ICustomerService
{
    Task<CustomerResponseDto> RegisterCustomerAsync(
        CustomerRegistrationDto request
    );

    Task<CustomerResponseDto?> GetCustomerByIdAsync(int customerId);

    Task<CustomerProfileDto?> GetCustomerProfileAsync(int customerId);

    Task<CustomerResponseDto?> UpdateCustomerAsync(
        int customerId,
        UpdateCustomerDto request
    );

    Task<bool> EmailExistsAsync(string email);

    Task<bool> PanNumberExistsAsync(string panNumber);
}
