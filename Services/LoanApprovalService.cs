using AutoMapper;
using LoanVerse.Constants;
using LoanVerse.DTOs.LoanApproval;
using LoanVerse.Helpers;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;

namespace LoanVerse.Services;

public class LoanApprovalService : ILoanApprovalService
{
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IEmailService _emailService;
    private readonly IMapper _mapper;

    private static readonly string[] DecisionReadyStatuses =
    {
        LoanApplicationStatuses.RecommendedForApproval,
        LoanApplicationStatuses.RecommendedForRejection
    };

    public LoanApprovalService(
        ILoanApplicationRepository loanApplicationRepository,
        INotificationRepository notificationRepository,
        IEmailService emailService,
        IMapper mapper)
    {
        _loanApplicationRepository = loanApplicationRepository;
        _notificationRepository = notificationRepository;
        _emailService = emailService;
        _mapper = mapper;
    }

    public async Task<LoanApprovalResponseDto> ApproveApplicationAsync(
        int applicationId,
        ApproveLoanDto request)
    {
        var application = await _loanApplicationRepository
            .GetByIdForUpdateAsync(applicationId);

        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {applicationId} was not found.");
        }

        if (!DecisionReadyStatuses.Contains(application.Status))
        {
            throw new InvalidOperationException(
                $"Application cannot be approved in status '{application.Status}'. It must be reviewed and recommended by a loan officer first.");
        }

        var product = application.LoanProduct;
        if (request.SanctionedLoanAmount < product.MinimumAmount ||
            request.SanctionedLoanAmount > product.MaximumAmount)
        {
            throw new ArgumentException(
                $"Sanctioned amount must be between {product.MinimumAmount:N2} and {product.MaximumAmount:N2} for '{product.ProductName}'.");
        }

        if (request.SanctionedLoanAmount > application.RequestedAmount)
        {
            throw new ArgumentException(
                $"Sanctioned amount ({request.SanctionedLoanAmount:N2}) cannot exceed the requested amount ({application.RequestedAmount:N2}).");
        }

        application.SanctionedLoanAmount = request.SanctionedLoanAmount;
        application.EmiAmount = EmiCalculator.CalculateMonthlyEmi(
            request.SanctionedLoanAmount,
            product.InterestRate,
            application.TenureMonths);
        application.Status = LoanApplicationStatuses.Approved;

        await _notificationRepository.AddAsync(new Notification
        {
            ApplicationId = application.ApplicationId,
            NotificationMessage = $"Congratulations! Your {product.ProductName} application is approved for ₹{request.SanctionedLoanAmount:N2}. Please accept or reject the offer.",
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });

        await _loanApplicationRepository.SaveChangesAsync();

        await _emailService.SendNotificationEmailAsync(
            GetCustomerEmail(application.Customer),
            application.Customer.FullName,
            $"LoanVerse — Congratulations! Your {product.ProductName} Is Approved",
            "Your Loan Offer Is Ready",
            $"Great news! Your {product.ProductName} application has been approved. Please sign in to accept or reject the sanctioned offer.",
            "Approved",
            new[]
            {
                ("Loan Product", product.ProductName),
                ("Sanctioned Amount", $"₹{request.SanctionedLoanAmount:N2}"),
                ("Interest Rate", $"{product.InterestRate:N2}% p.a."),
                ("Tenure", $"{application.TenureMonths} months"),
                ("Monthly EMI", $"₹{application.EmiAmount:N2}")
            });

        var response = _mapper.Map<LoanApprovalResponseDto>(application);
        response.Remarks = request.Remarks?.Trim();
        return response;
    }

    public async Task<LoanApprovalResponseDto> RejectApplicationAsync(
        int applicationId,
        RejectLoanDto request)
    {
        var application = await _loanApplicationRepository
            .GetByIdForUpdateAsync(applicationId);

        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {applicationId} was not found.");
        }

        if (!DecisionReadyStatuses.Contains(application.Status))
        {
            throw new InvalidOperationException(
                $"Application cannot be rejected in status '{application.Status}'. It must be reviewed and recommended by a loan officer first.");
        }

        application.SanctionedLoanAmount = null;
        application.Status = LoanApplicationStatuses.Rejected;

        await _notificationRepository.AddAsync(new Notification
        {
            ApplicationId = application.ApplicationId,
            NotificationMessage = $"Your {application.LoanProduct.ProductName} application was not approved at this time.",
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });

        await _loanApplicationRepository.SaveChangesAsync();

        await _emailService.SendNotificationEmailAsync(
            GetCustomerEmail(application.Customer),
            application.Customer.FullName,
            $"LoanVerse — Update on Your {application.LoanProduct.ProductName} Application",
            "Application Decision Update",
            $"Thank you for applying with LoanVerse. After careful review, we are unable to approve your {application.LoanProduct.ProductName} application at this time.",
            "Not Approved",
            new[]
            {
                ("Loan Product", application.LoanProduct.ProductName),
                ("Remarks", request.Remarks?.Trim() ?? "—")
            });

        var response = _mapper.Map<LoanApprovalResponseDto>(application);
        response.Remarks = request.Remarks?.Trim();
        return response;
    }

    public async Task<LoanApprovalResponseDto?> GetApprovalDetailsAsync(int applicationId)
    {
        var application = await _loanApplicationRepository.GetByIdAsync(applicationId);
        return application is null
            ? null
            : _mapper.Map<LoanApprovalResponseDto>(application);
    }

    public async Task<LoanApprovalResponseDto> SubmitCustomerDecisionAsync(
        int applicationId,
        CustomerDecisionDto request)
    {
        var application = await _loanApplicationRepository
            .GetByIdForUpdateAsync(applicationId);

        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {applicationId} was not found.");
        }

        if (application.Status != LoanApplicationStatuses.Approved)
        {
            throw new InvalidOperationException(
                $"Customer decision is only allowed when application status is '{LoanApplicationStatuses.Approved}'. Current status: '{application.Status}'.");
        }

        var accepted = request.Decision.Trim().Equals(
            "Accept", StringComparison.OrdinalIgnoreCase);

        if (accepted)
        {
            application.CustomerDecision = "Accepted";
            application.DecidedAmount = application.SanctionedLoanAmount;
            application.Status = LoanApplicationStatuses.OfferAccepted;
        }
        else
        {
            application.CustomerDecision = "Rejected";
            application.DecidedAmount = 0m;
            application.Status = LoanApplicationStatuses.OfferRejected;
        }

        await _notificationRepository.AddAsync(new Notification
        {
            ApplicationId = application.ApplicationId,
            NotificationMessage = accepted
                ? $"Offer accepted for your {application.LoanProduct.ProductName} application. Disbursement is now pending."
                : $"Offer rejected for your {application.LoanProduct.ProductName} application.",
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });

        await _loanApplicationRepository.SaveChangesAsync();

        var decisionText = accepted ? "Accepted" : "Rejected";

        await _emailService.SendNotificationEmailAsync(
            GetCustomerEmail(application.Customer),
            application.Customer.FullName,
            $"LoanVerse — Offer {decisionText} ({application.LoanProduct.ProductName})",
            $"Loan Offer {decisionText}",
            accepted
                ? $"Thank you for accepting your {application.LoanProduct.ProductName} offer! Our team will initiate disbursement shortly."
                : $"Your decision to decline the {application.LoanProduct.ProductName} offer has been recorded.",
            decisionText,
            new[]
            {
                ("Loan Product", application.LoanProduct.ProductName),
                ("Sanctioned Amount", application.SanctionedLoanAmount.HasValue ? $"₹{application.SanctionedLoanAmount.Value:N2}" : "—")
            });

        await _emailService.NotifyAdminsAsync(
            $"LoanVerse — Customer {decisionText} {application.LoanProduct.ProductName} Offer",
            $"Customer {decisionText} Loan Offer",
            $"{application.Customer.FullName} has {decisionText.ToLowerInvariant()} the sanctioned {application.LoanProduct.ProductName} offer.",
            accepted ? "Ready for Disbursement" : "Offer Declined",
            new[]
            {
                ("Customer", application.Customer.FullName),
                ("Loan Product", application.LoanProduct.ProductName),
                ("Sanctioned Amount", application.SanctionedLoanAmount.HasValue ? $"₹{application.SanctionedLoanAmount.Value:N2}" : "—")
            });

        var response = _mapper.Map<LoanApprovalResponseDto>(application);
        response.Remarks = request.Remarks?.Trim();
        return response;
    }

    private static string? GetCustomerEmail(LoanVerse.Models.Customer customer)
    {
        return string.IsNullOrWhiteSpace(customer.RegisteredEmail)
            ? customer.User?.Email
            : customer.RegisteredEmail;
    }
}
