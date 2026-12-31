using AutoMapper;
using LoanVerse.DTOs.LoanApplication;
using LoanVerse.Models;

namespace LoanVerse.Mappings;

public class LoanApplicationMappingProfile : Profile
{
    public LoanApplicationMappingProfile()
    {
        // Create DTO -> Entity
        CreateMap<CreateLoanApplicationDto, LoanApplication>()
            .ForMember(dest => dest.ApplicationId, opt => opt.Ignore())
            .ForMember(dest => dest.AssignedOfficerId, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.SanctionedLoanAmount, opt => opt.Ignore())
            .ForMember(dest => dest.OutstandingAmount, opt => opt.Ignore())
            .ForMember(dest => dest.EmiAmount, opt => opt.Ignore())
            .ForMember(dest => dest.NextEmiDate, opt => opt.Ignore())
            .ForMember(dest => dest.DecidedAmount, opt => opt.Ignore())
            .ForMember(dest => dest.CustomerDecision, opt => opt.Ignore())
            .ForMember(dest => dest.Customer, opt => opt.Ignore())
            .ForMember(dest => dest.LoanProduct, opt => opt.Ignore())
            .ForMember(dest => dest.AssignedOfficer, opt => opt.Ignore())
            .ForMember(dest => dest.CibilDetails, opt => opt.Ignore())
            .ForMember(dest => dest.Repayments, opt => opt.Ignore())
            .ForMember(dest => dest.Notifications, opt => opt.Ignore())
            .ForMember(dest => dest.ContactRequests, opt => opt.Ignore());

        // Update DTO -> Entity (update tracked entity in place)
        CreateMap<UpdateLoanApplicationDto, LoanApplication>()
            .ForMember(dest => dest.ApplicationId, opt => opt.Ignore())
            .ForMember(dest => dest.CustomerId, opt => opt.Ignore())
            .ForMember(dest => dest.AssignedOfficerId, opt => opt.Ignore())
            .ForMember(dest => dest.Status, opt => opt.Ignore())
            .ForMember(dest => dest.SanctionedLoanAmount, opt => opt.Ignore())
            .ForMember(dest => dest.OutstandingAmount, opt => opt.Ignore())
            .ForMember(dest => dest.EmiAmount, opt => opt.Ignore())
            .ForMember(dest => dest.NextEmiDate, opt => opt.Ignore())
            .ForMember(dest => dest.DecidedAmount, opt => opt.Ignore())
            .ForMember(dest => dest.CustomerDecision, opt => opt.Ignore())
            .ForMember(dest => dest.Customer, opt => opt.Ignore())
            .ForMember(dest => dest.LoanProduct, opt => opt.Ignore())
            .ForMember(dest => dest.AssignedOfficer, opt => opt.Ignore())
            .ForMember(dest => dest.CibilDetails, opt => opt.Ignore())
            .ForMember(dest => dest.Repayments, opt => opt.Ignore())
            .ForMember(dest => dest.Notifications, opt => opt.Ignore())
            .ForMember(dest => dest.ContactRequests, opt => opt.Ignore());

        // Entity -> Response DTO
        CreateMap<LoanApplication, LoanApplicationResponseDto>()
            .ForMember(
                dest => dest.CustomerName,
                opt => opt.MapFrom(src => src.Customer != null ? src.Customer.FullName : string.Empty))
            .ForMember(
                dest => dest.ProductName,
                opt => opt.MapFrom(src => src.LoanProduct != null ? src.LoanProduct.ProductName : string.Empty))
            .ForMember(
                dest => dest.InterestRate,
                opt => opt.MapFrom(src => src.LoanProduct != null ? src.LoanProduct.InterestRate : 0m))
            .ForMember(
                dest => dest.AssignedOfficerName,
                opt => opt.MapFrom(src => src.AssignedOfficer != null ? src.AssignedOfficer.FullName : null));

        // Entity -> Status DTO
        CreateMap<LoanApplication, LoanApplicationStatusDto>()
            .ForMember(
                dest => dest.ProductName,
                opt => opt.MapFrom(src => src.LoanProduct != null ? src.LoanProduct.ProductName : string.Empty))
            .ForMember(
                dest => dest.AssignedOfficerName,
                opt => opt.MapFrom(src => src.AssignedOfficer != null ? src.AssignedOfficer.FullName : null));
    }
}
