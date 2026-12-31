using AutoMapper;
using LoanVerse.DTOs.LoanApproval;
using LoanVerse.Models;

namespace LoanVerse.Mappings;

public class LoanApprovalMappingProfile : Profile
{
    public LoanApprovalMappingProfile()
    {
        CreateMap<LoanApplication, LoanApprovalResponseDto>()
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
                dest => dest.Remarks,
                opt => opt.Ignore());
    }
}
