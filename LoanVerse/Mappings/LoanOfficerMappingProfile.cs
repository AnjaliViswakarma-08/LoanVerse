using AutoMapper;
using LoanVerse.DTOs.LoanOfficer;
using LoanVerse.Models;

namespace LoanVerse.Mappings;

public class LoanOfficerMappingProfile : Profile
{
    public LoanOfficerMappingProfile()
    {
        // EmployeeDetails -> LoanOfficerResponseDto (PasswordHash intentionally excluded)
        CreateMap<EmployeeDetails, LoanOfficerResponseDto>();

        // CibilDetails -> CibilKycSummaryDto
        CreateMap<CibilDetails, CibilKycSummaryDto>()
            .ForMember(
                dest => dest.RiskCategory,
                opt => opt.MapFrom(src => GetRiskCategory(src.CibilScore)));

        // LoanApplication -> OfficerApplicationDetailDto
        CreateMap<LoanApplication, OfficerApplicationDetailDto>()
            .ForMember(
                dest => dest.CustomerName,
                opt => opt.MapFrom(src => src.Customer != null ? src.Customer.FullName : string.Empty))
            .ForMember(
                dest => dest.CustomerPanNumber,
                opt => opt.MapFrom(src => src.Customer != null ? src.Customer.PanNumber : string.Empty))
            .ForMember(
                dest => dest.ProductName,
                opt => opt.MapFrom(src => src.LoanProduct != null ? src.LoanProduct.ProductName : string.Empty))
            .ForMember(
                dest => dest.InterestRate,
                opt => opt.MapFrom(src => src.LoanProduct != null ? src.LoanProduct.InterestRate : 0m))
            .ForMember(
                dest => dest.AssignedOfficerName,
                opt => opt.MapFrom(src => src.AssignedOfficer != null ? src.AssignedOfficer.FullName : null))
            .ForMember(
                dest => dest.KycAndCibil,
                opt => opt.MapFrom(src => src.CibilDetails));
    }

    private static string? GetRiskCategory(int? score)
    {
        if (!score.HasValue) return null;
        if (score.Value >= 750) return "Excellent";
        if (score.Value >= 700) return "Good";
        if (score.Value >= 650) return "Fair";
        return "Poor";
    }
}
