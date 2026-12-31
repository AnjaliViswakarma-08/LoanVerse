using AutoMapper;
using LoanVerse.DTOs.Repayment;
using LoanVerse.Models;

namespace LoanVerse.Mappings;

public class RepaymentMappingProfile : Profile
{
    public RepaymentMappingProfile()
    {
        CreateMap<EmiSchedule, EmiScheduleItemDto>()
            .ForMember(dest => dest.DaysOverdue, opt => opt.Ignore());

        CreateMap<Repayment, RepaymentResponseDto>()
            .ForMember(
                dest => dest.CustomerName,
                opt => opt.MapFrom(src =>
                    src.LoanApplication != null && src.LoanApplication.Customer != null
                        ? src.LoanApplication.Customer.FullName
                        : string.Empty))
            .ForMember(
                dest => dest.ApplicationStatus,
                opt => opt.MapFrom(src => src.LoanApplication != null ? src.LoanApplication.Status : string.Empty))
            .ForMember(
                dest => dest.NextEmiDate,
                opt => opt.MapFrom(src => src.LoanApplication != null ? src.LoanApplication.NextEmiDate : null))
            .ForMember(
                dest => dest.InstallmentsMarkedPaid,
                opt => opt.Ignore());

        CreateMap<EmiSchedule, OverdueInstallmentDto>()
            .ForMember(
                dest => dest.CustomerId,
                opt => opt.MapFrom(src => src.LoanApplication != null ? src.LoanApplication.CustomerId : 0))
            .ForMember(
                dest => dest.CustomerName,
                opt => opt.MapFrom(src =>
                    src.LoanApplication != null && src.LoanApplication.Customer != null
                        ? src.LoanApplication.Customer.FullName
                        : string.Empty))
            .ForMember(
                dest => dest.ProductName,
                opt => opt.MapFrom(src =>
                    src.LoanApplication != null && src.LoanApplication.LoanProduct != null
                        ? src.LoanApplication.LoanProduct.ProductName
                        : string.Empty))
            .ForMember(dest => dest.DaysOverdue, opt => opt.Ignore());
    }
}
