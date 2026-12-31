using AutoMapper;
using LoanVerse.DTOs.Disbursement;
using LoanVerse.Models;

namespace LoanVerse.Mappings;

public class DisbursementMappingProfile : Profile
{
    public DisbursementMappingProfile()
    {
        CreateMap<Disbursement, DisbursementResponseDto>()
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
                dest => dest.DisbursementStatus,
                opt => opt.MapFrom(src => src.Status))
            .ForMember(
                dest => dest.ApplicationStatus,
                opt => opt.MapFrom(src => src.LoanApplication != null ? src.LoanApplication.Status : string.Empty))
            .ForMember(
                dest => dest.OutstandingAmount,
                opt => opt.MapFrom(src => src.LoanApplication != null ? src.LoanApplication.OutstandingAmount : null))
            .ForMember(
                dest => dest.NextEmiDate,
                opt => opt.MapFrom(src => src.LoanApplication != null ? src.LoanApplication.NextEmiDate : null));
    }
}
