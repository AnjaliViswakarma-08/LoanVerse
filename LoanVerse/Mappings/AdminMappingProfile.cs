using AutoMapper;
using LoanVerse.DTOs.Admin;
using LoanVerse.Models;

namespace LoanVerse.Mappings;

public class AdminMappingProfile : Profile
{
    public AdminMappingProfile()
    {
        // EmployeeDetails -> EmployeeResponseDto (PasswordHash excluded)
        CreateMap<EmployeeDetails, EmployeeResponseDto>();

        // CreateEmployeeDto -> EmployeeDetails (PasswordHash handled with BCrypt in service)
        CreateMap<CreateEmployeeDto, EmployeeDetails>()
            .ForMember(dest => dest.EmployeeId, opt => opt.Ignore())
            .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
            .ForMember(dest => dest.LoanApplications, opt => opt.Ignore());
    }
}
