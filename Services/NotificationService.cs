using AutoMapper;
using LoanVerse.DTOs.Notification;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;

namespace LoanVerse.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IEmailService _emailService;
    private readonly IMapper _mapper;

    public NotificationService(
        INotificationRepository notificationRepository,
        ILoanApplicationRepository loanApplicationRepository,
        ICustomerRepository customerRepository,
        IEmailService emailService,
        IMapper mapper)
    {
        _notificationRepository = notificationRepository;
        _loanApplicationRepository = loanApplicationRepository;
        _customerRepository = customerRepository;
        _emailService = emailService;
        _mapper = mapper;
    }

    public async Task<NotificationResponseDto> CreateNotificationAsync(
        CreateNotificationDto request)
    {
        var application = await _loanApplicationRepository
            .GetByIdAsync(request.ApplicationId);

        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {request.ApplicationId} was not found.");
        }

        var notification = new Notification
        {
            ApplicationId = request.ApplicationId,
            NotificationMessage = request.NotificationMessage.Trim(),
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        await _notificationRepository.AddAsync(notification);
        await _notificationRepository.SaveChangesAsync();

        var recipientEmail = string.IsNullOrWhiteSpace(application.Customer.RegisteredEmail)
            ? application.Customer.User?.Email
            : application.Customer.RegisteredEmail;

        await _emailService.SendNotificationEmailAsync(
            recipientEmail,
            application.Customer.FullName,
            $"LoanVerse — Update on Your {application.LoanProduct.ProductName}",
            $"Message Regarding Your {application.LoanProduct.ProductName}",
            notification.NotificationMessage,
            "Notification",
            new[] { ("Loan Product", application.LoanProduct.ProductName) });

        var saved = await _notificationRepository.GetByIdAsync(notification.NotificationId);
        return _mapper.Map<NotificationResponseDto>(saved!);
    }

    public async Task<List<NotificationResponseDto>> GetByCustomerIdAsync(int customerId)
    {
        var customer = await _customerRepository.GetCustomerByIdAsync(customerId);
        if (customer is null)
        {
            throw new KeyNotFoundException(
                $"Customer with ID {customerId} was not found.");
        }

        var list = await _notificationRepository.GetByCustomerIdAsync(customerId);
        return _mapper.Map<List<NotificationResponseDto>>(list);
    }

    public async Task<NotificationResponseDto?> GetByIdAsync(int notificationId)
    {
        var item = await _notificationRepository.GetByIdAsync(notificationId);
        return item is null ? null : _mapper.Map<NotificationResponseDto>(item);
    }

    public async Task<NotificationResponseDto?> MarkAsReadAsync(int notificationId)
    {
        var item = await _notificationRepository.GetByIdForUpdateAsync(notificationId);
        if (item is null)
        {
            return null;
        }

        item.IsRead = true;
        await _notificationRepository.SaveChangesAsync();
        return _mapper.Map<NotificationResponseDto>(item);
    }

    public async Task<int> MarkAllAsReadAsync(int customerId)
    {
        var customer = await _customerRepository.GetCustomerByIdAsync(customerId);
        if (customer is null)
        {
            throw new KeyNotFoundException(
                $"Customer with ID {customerId} was not found.");
        }

        var unread = await _notificationRepository
            .GetUnreadByCustomerIdForUpdateAsync(customerId);

        foreach (var item in unread)
        {
            item.IsRead = true;
        }

        if (unread.Count > 0)
        {
            await _notificationRepository.SaveChangesAsync();
        }

        return unread.Count;
    }
}
