using AutoMapper;
using LoanVerse.DTOs.LoanProduct;
using LoanVerse.Models;

namespace LoanVerse.Mappings;

public class LoanProductMappingProfile : Profile
{
    public LoanProductMappingProfile()
    {
        // Entity -> Response DTO
        CreateMap<LoanProduct, LoanProductResponseDto>();

        // Create DTO -> Entity
        CreateMap<CreateLoanProductDto, LoanProduct>()
            .ForMember(dest => dest.ProductId, opt => opt.Ignore())
            .ForMember(dest => dest.LoanApplications, opt => opt.Ignore());

        // Update DTO -> Entity (update tracked entity in place; keep IsActive untouched)
        CreateMap<UpdateLoanProductDto, LoanProduct>()
            .ForMember(dest => dest.ProductId, opt => opt.Ignore())
            .ForMember(dest => dest.IsActive, opt => opt.Ignore())
            .ForMember(dest => dest.LoanApplications, opt => opt.Ignore());
    }
}
