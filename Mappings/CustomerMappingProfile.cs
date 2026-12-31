using AutoMapper;
using LoanVerse.DTOs.Customer;
using LoanVerse.Models;

namespace LoanVerse.Mappings;

public class CustomerMappingProfile : Profile
{
    public CustomerMappingProfile()
    {
        // Registration DTO -> Customer entity
        CreateMap<CustomerRegistrationDto, Customer>()
            .ForMember(
                dest => dest.CustomerId,
                opt => opt.Ignore())
            .ForMember(
                dest => dest.RegisteredEmail,
                opt => opt.MapFrom(src =>
                    string.IsNullOrWhiteSpace(src.RegisteredEmail)
                        ? src.Email
                        : src.RegisteredEmail))
            .ForMember(
                dest => dest.RegisteredMobile,
                opt => opt.MapFrom(src =>
                    string.IsNullOrWhiteSpace(src.RegisteredMobile)
                        ? src.PhoneNumber
                        : src.RegisteredMobile))
            .ForMember(
                dest => dest.CustomerSince,
                opt => opt.MapFrom(src =>
                    DateOnly.FromDateTime(DateTime.UtcNow)))
            .ForMember(
                dest => dest.User,
                opt => opt.Ignore());

        // Registration DTO -> User entity
        CreateMap<CustomerRegistrationDto, User>()
            .ForMember(
                dest => dest.UserId,
                opt => opt.Ignore())
            .ForMember(
                dest => dest.CustomerId,
                opt => opt.Ignore())
            .ForMember(
                dest => dest.PasswordHash,
                opt => opt.Ignore())
            .ForMember(
                dest => dest.Email,
                opt => opt.MapFrom(src => src.Email))
            .ForMember(
                dest => dest.PhoneNumber,
                opt => opt.MapFrom(src => src.PhoneNumber))
            .ForMember(
                dest => dest.Customer,
                opt => opt.Ignore())
            .ForMember(
                dest => dest.Otps,
                opt => opt.Ignore());

        // Customer entity -> Response DTO
        CreateMap<Customer, CustomerResponseDto>();

        // Customer entity (+ User) -> Profile DTO
        CreateMap<Customer, CustomerProfileDto>()
            .ForMember(
                dest => dest.UserId,
                opt => opt.MapFrom(src =>
                    src.User != null ? src.User.UserId : (int?)null))
            .ForMember(
                dest => dest.Email,
                opt => opt.MapFrom(src =>
                    src.User != null ? src.User.Email : null))
            .ForMember(
                dest => dest.PhoneNumber,
                opt => opt.MapFrom(src =>
                    src.User != null ? src.User.PhoneNumber : null));

        // Update DTO -> Customer entity (update tracked entity in place)
        CreateMap<UpdateCustomerDto, Customer>()
            .ForMember(dest => dest.CustomerId, opt => opt.Ignore())
            .ForMember(dest => dest.PanNumber, opt => opt.Ignore())
            .ForMember(dest => dest.CustomerSince, opt => opt.Ignore())
            .ForMember(dest => dest.AccountNumber, opt => opt.Ignore())
            .ForMember(dest => dest.AvailableBalance, opt => opt.Ignore())
            .ForMember(dest => dest.AverageBalance, opt => opt.Ignore())
            .ForMember(dest => dest.AverageMonthlyBalance, opt => opt.Ignore())
            .ForMember(dest => dest.ReturnedPaymentCount, opt => opt.Ignore())
            .ForMember(dest => dest.RepaymentRate, opt => opt.Ignore())
            .ForMember(dest => dest.User, opt => opt.Ignore())
            .ForMember(dest => dest.LoanApplications, opt => opt.Ignore())
            .ForMember(dest => dest.Feedbacks, opt => opt.Ignore())
            .ForMember(dest => dest.CibilRecords, opt => opt.Ignore());
    }
}
