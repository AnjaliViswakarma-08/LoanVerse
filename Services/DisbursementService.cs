using AutoMapper;
using LoanVerse.Constants;
using LoanVerse.DTOs.Disbursement;
using LoanVerse.Helpers;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;

namespace LoanVerse.Services;

public class DisbursementService : IDisbursementService
{
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly IDisbursementRepository _disbursementRepository;
    private readonly IRepaymentRepository _repaymentRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IEmailService _emailService;
    private readonly IMapper _mapper;

    public DisbursementService(
        ILoanApplicationRepository loanApplicationRepository,
        IDisbursementRepository disbursementRepository,
        IRepaymentRepository repaymentRepository,
        INotificationRepository notificationRepository,
        IEmailService emailService,
        IMapper mapper)
    {
        _loanApplicationRepository = loanApplicationRepository;
        _disbursementRepository = disbursementRepository;
        _repaymentRepository = repaymentRepository;
        _notificationRepository = notificationRepository;
        _emailService = emailService;
        _mapper = mapper;
    }

    public async Task<DisbursementResponseDto> InitiateDisbursementAsync(
        int applicationId,
        InitiateDisbursementDto request)
    {
        var application = await _loanApplicationRepository
            .GetByIdForUpdateAsync(applicationId);

        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {applicationId} was not found.");
        }

        var existingDisbursement = await _disbursementRepository
            .GetByApplicationIdAsync(applicationId);

        if (application.Status == LoanApplicationStatuses.Disbursed ||
            existingDisbursement is not null)
        {
            throw new InvalidOperationException(
                $"Loan application {applicationId} has already been disbursed.");
        }

        if (application.Status != LoanApplicationStatuses.OfferAccepted)
        {
            throw new InvalidOperationException(
                $"Customer must accept the sanctioned offer before disbursement. Current status: '{application.Status}'.");
        }

        if (!application.SanctionedLoanAmount.HasValue ||
            application.SanctionedLoanAmount.Value <= 0)
        {
            throw new InvalidOperationException(
                "A valid sanctioned loan amount is required before disbursement.");
        }

        var disbursedAmount = application.SanctionedLoanAmount.Value;
        var nowUtc = DateTime.UtcNow;

        var disbursement = new Disbursement
        {
            ApplicationId = application.ApplicationId,
            DisbursedAmount = disbursedAmount,
            TransactionReference = $"TXN-LV-{applicationId:D4}-{nowUtc:yyyyMMddHHmmss}",
            PaymentMode = request.PaymentMode.Trim(),
            Status = "Completed",
            DisbursedAt = nowUtc
        };

        var firstDueDate = DateOnly.FromDateTime(nowUtc).AddMonths(1);
        application.Status = LoanApplicationStatuses.Disbursed;
        application.OutstandingAmount = disbursedAmount;
        application.NextEmiDate = firstDueDate;

        var schedule = EmiCalculator.GenerateSchedule(
            application.ApplicationId,
            disbursedAmount,
            application.LoanProduct.InterestRate,
            application.TenureMonths,
            firstDueDate);

        await _disbursementRepository.AddAsync(disbursement);
        await _repaymentRepository.AddEmiSchedulesAsync(schedule);
        await _notificationRepository.AddAsync(new Notification
        {
            ApplicationId = application.ApplicationId,
            NotificationMessage = $"₹{disbursedAmount:N2} has been disbursed for your {application.LoanProduct.ProductName} (Ref: {disbursement.TransactionReference}). First EMI due on {firstDueDate:dd MMM yyyy}.",
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });
        await _disbursementRepository.SaveChangesAsync();

        var customerEmail = string.IsNullOrWhiteSpace(application.Customer.RegisteredEmail)
            ? application.Customer.User?.Email
            : application.Customer.RegisteredEmail;

        await _emailService.SendNotificationEmailAsync(
            customerEmail,
            application.Customer.FullName,
            $"LoanVerse — Funds Disbursed for Your {application.LoanProduct.ProductName}",
            "Loan Funds Disbursed!",
            $"Your {application.LoanProduct.ProductName} funds have been disbursed and your EMI schedule is now active in your dashboard.",
            "Disbursed",
            new[]
            {
                ("Loan Product", application.LoanProduct.ProductName),
                ("Disbursed Amount", $"₹{disbursedAmount:N2}"),
                ("Payment Mode", disbursement.PaymentMode),
                ("Transaction Reference", disbursement.TransactionReference),
                ("First EMI Due Date", $"{firstDueDate:dd MMM yyyy}")
            });

        var saved = await _disbursementRepository.GetByApplicationIdAsync(applicationId);
        return _mapper.Map<DisbursementResponseDto>(saved!);
    }

    public async Task<DisbursementResponseDto?> GetDisbursementStatusAsync(
        int applicationId)
    {
        var disbursement = await _disbursementRepository
            .GetByApplicationIdAsync(applicationId);

        return disbursement is null
            ? null
            : _mapper.Map<DisbursementResponseDto>(disbursement);
    }
}
