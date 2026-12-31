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
    private readonly IMapper _mapper;

    private static readonly string[] DecisionReadyStatuses =
    {
        LoanApplicationStatuses.RecommendedForApproval,
        LoanApplicationStatuses.RecommendedForRejection
    };

    public LoanApprovalService(
        ILoanApplicationRepository loanApplicationRepository,
        INotificationRepository notificationRepository,
        IMapper mapper)
    {
        _loanApplicationRepository = loanApplicationRepository;
        _notificationRepository = notificationRepository;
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

        var response = _mapper.Map<LoanApprovalResponseDto>(application);
        response.Remarks = request.Remarks?.Trim();
        return response;
    }
}
