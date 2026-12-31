using AutoMapper;
using LoanVerse.DTOs.ContactUs;
using LoanVerse.DTOs.Feedback;
using LoanVerse.DTOs.Notification;
using LoanVerse.Models;

namespace LoanVerse.Mappings;

public class SupportModulesMappingProfile : Profile
{
    public SupportModulesMappingProfile()
    {
        CreateMap<Feedback, FeedbackResponseDto>()
            .ForMember(
                dest => dest.CustomerName,
                opt => opt.MapFrom(src => src.Customer != null ? src.Customer.FullName : string.Empty));

        CreateMap<Notification, NotificationResponseDto>()
            .ForMember(
                dest => dest.CustomerId,
                opt => opt.MapFrom(src => src.LoanApplication != null ? src.LoanApplication.CustomerId : 0));

        CreateMap<ContactUs, ContactUsResponseDto>()
            .ForMember(
                dest => dest.CustomerId,
                opt => opt.MapFrom(src => src.LoanApplication != null ? src.LoanApplication.CustomerId : 0))
            .ForMember(
                dest => dest.CustomerName,
                opt => opt.MapFrom(src =>
                    src.LoanApplication != null && src.LoanApplication.Customer != null
                        ? src.LoanApplication.Customer.FullName
                        : string.Empty));
    }
}
