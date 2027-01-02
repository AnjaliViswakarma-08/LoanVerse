using AutoMapper;
using LoanVerse.Constants;
using LoanVerse.DTOs.LoanOfficer;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;

namespace LoanVerse.Services;

public class LoanOfficerService : ILoanOfficerService
{
    private readonly ILoanOfficerRepository _loanOfficerRepository;
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IEmailService _emailService;
    private readonly IMapper _mapper;

    public LoanOfficerService(
        ILoanOfficerRepository loanOfficerRepository,
        ILoanApplicationRepository loanApplicationRepository,
        INotificationRepository notificationRepository,
        IEmailService emailService,
        IMapper mapper)
    {
        _loanOfficerRepository = loanOfficerRepository;
        _loanApplicationRepository = loanApplicationRepository;
        _notificationRepository = notificationRepository;
        _emailService = emailService;
        _mapper = mapper;
    }

    public async Task<List<LoanOfficerResponseDto>> GetAllOfficersAsync()
    {
        var officers = await _loanOfficerRepository.GetAllOfficersAsync();
        return _mapper.Map<List<LoanOfficerResponseDto>>(officers);
    }

    public async Task<LoanOfficerResponseDto?> GetOfficerByIdAsync(int officerId)
    {
        var officer = await _loanOfficerRepository.GetOfficerByIdAsync(officerId);
        return officer is null ? null : _mapper.Map<LoanOfficerResponseDto>(officer);
    }

    public async Task<List<OfficerApplicationDetailDto>> GetAssignedApplicationsAsync(
        int officerId)
    {
        var officer = await _loanOfficerRepository.GetOfficerByIdAsync(officerId);
        if (officer is null)
        {
            throw new KeyNotFoundException(
                $"Loan officer with ID {officerId} was not found.");
        }

        var applications = await _loanApplicationRepository
            .GetByAssignedOfficerIdAsync(officerId);

        return _mapper.Map<List<OfficerApplicationDetailDto>>(applications);
    }

    public async Task<LoanOfficerDashboardDto> GetOfficerDashboardAsync(int officerId)
    {
        var officer = await _loanOfficerRepository.GetOfficerByIdAsync(officerId);
        if (officer is null)
        {
            throw new KeyNotFoundException(
                $"Loan officer with ID {officerId} was not found.");
        }

        var applications = await _loanApplicationRepository
            .GetByAssignedOfficerIdAsync(officerId);

        var pendingStatuses = new[]
        {
            LoanApplicationStatuses.Assigned,
            LoanApplicationStatuses.UnderReview,
            LoanApplicationStatuses.KycVerified
        };

        var approvedStatuses = new[]
        {
            LoanApplicationStatuses.Approved,
            LoanApplicationStatuses.OfferAccepted,
            LoanApplicationStatuses.Disbursed,
            LoanApplicationStatuses.Closed
        };

        var rejectedStatuses = new[]
        {
            LoanApplicationStatuses.Rejected,
            LoanApplicationStatuses.OfferRejected
        };

        return new LoanOfficerDashboardDto
        {
            OfficerId = officer.EmployeeId,
            OfficerName = officer.FullName,
            AccountStatus = officer.AccountStatus,
            TotalAssignedApplications = applications.Count,
            PendingReviewCount = applications.Count(a => pendingStatuses.Contains(a.Status)),
            RecommendedForApprovalCount = applications.Count(a =>
                a.Status == LoanApplicationStatuses.RecommendedForApproval),
            RecommendedForRejectionCount = applications.Count(a =>
                a.Status == LoanApplicationStatuses.RecommendedForRejection),
            ApprovedCount = applications.Count(a => approvedStatuses.Contains(a.Status)),
            RejectedCount = applications.Count(a => rejectedStatuses.Contains(a.Status))
        };
    }

    public async Task<LoanOfficerResponseDto?> UpdateOfficerStatusAsync(
        int officerId,
        UpdateOfficerStatusDto request)
    {
        var officer = await _loanOfficerRepository.GetOfficerForUpdateAsync(officerId);
        if (officer is null)
        {
            return null;
        }

        var normalizedStatus = request.AccountStatus.Trim();
        officer.AccountStatus = normalizedStatus.Equals(
            EmployeeAccountStatuses.Active, StringComparison.OrdinalIgnoreCase)
            ? EmployeeAccountStatuses.Active
            : EmployeeAccountStatuses.Inactive;

        await _loanOfficerRepository.SaveChangesAsync();
        return _mapper.Map<LoanOfficerResponseDto>(officer);
    }

    public async Task<List<OfficerApplicationDetailDto>> GetPendingApplicationsAsync()
    {
        var applications = await _loanApplicationRepository.GetPendingAsync();
        return _mapper.Map<List<OfficerApplicationDetailDto>>(applications);
    }

    public async Task<OfficerApplicationDetailDto?> GetApplicationDetailAsync(
        int applicationId)
    {
        var application = await _loanApplicationRepository.GetByIdAsync(applicationId);
        return application is null
            ? null
            : _mapper.Map<OfficerApplicationDetailDto>(application);
    }

    public async Task<OfficerApplicationDetailDto> AssignApplicationAsync(
        int applicationId,
        AssignOfficerDto request,
        bool allowReassign = true)
    {
        var application = await _loanApplicationRepository
            .GetByIdForUpdateAsync(applicationId);

        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {applicationId} was not found.");
        }

        if (application.Status != LoanApplicationStatuses.Submitted &&
            application.Status != LoanApplicationStatuses.Assigned)
        {
            throw new InvalidOperationException(
                $"Application cannot be assigned in status '{application.Status}'.");
        }

        var officer = await _loanOfficerRepository.GetOfficerByIdAsync(request.OfficerId);
        if (officer is null)
        {
            throw new KeyNotFoundException(
                $"Loan officer with ID {request.OfficerId} was not found.");
        }

        if (officer.AccountStatus != EmployeeAccountStatuses.Active)
        {
            throw new InvalidOperationException(
                $"Loan officer '{officer.FullName}' is inactive and cannot be assigned.");
        }

        if (!allowReassign)
        {
            // Atomic conditional UPDATE prevents two officers from claiming the same application concurrently.
            var claimed = await _loanApplicationRepository
                .TryClaimApplicationAsync(applicationId, request.OfficerId);

            if (!claimed)
            {
                var latest = await _loanApplicationRepository.GetByIdAsync(applicationId);
                if (latest is not null &&
                    latest.AssignedOfficerId.HasValue &&
                    latest.AssignedOfficerId.Value != request.OfficerId)
                {
                    throw new UnauthorizedAccessException(
                        "This application is already assigned to another loan officer.");
                }

                throw new InvalidOperationException(
                    $"Application cannot be claimed in status '{latest?.Status ?? application.Status}'.");
            }
        }
        else
        {
            application.AssignedOfficerId = officer.EmployeeId;
            application.Status = LoanApplicationStatuses.Assigned;
        }

        await _notificationRepository.AddAsync(new Notification
        {
            ApplicationId = application.ApplicationId,
            NotificationMessage = $"Loan officer {officer.FullName} has been assigned to review your {application.LoanProduct.ProductName} application.",
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });

        await _loanApplicationRepository.SaveChangesAsync();

        var customerEmail = GetCustomerEmail(application.Customer);

        await _emailService.SendNotificationEmailAsync(
            customerEmail,
            application.Customer.FullName,
            $"LoanVerse — Officer Assigned to Your {application.LoanProduct.ProductName}",
            "Loan Officer Assigned",
            $"Loan officer {officer.FullName} has been assigned to review your {application.LoanProduct.ProductName} application.",
            "Assigned",
            new[]
            {
                ("Loan Product", application.LoanProduct.ProductName),
                ("Assigned Officer", officer.FullName)
            });

        await _emailService.SendNotificationEmailAsync(
            officer.Email,
            officer.FullName,
            $"LoanVerse — New {application.LoanProduct.ProductName} Assigned",
            "Application Assigned to You",
            $"You have claimed a {application.LoanProduct.ProductName} application from {application.Customer.FullName}.",
            "Assigned",
            new[]
            {
                ("Customer", application.Customer.FullName),
                ("Loan Product", application.LoanProduct.ProductName),
                ("Requested Amount", $"₹{application.RequestedAmount:N2}")
            },
            "Sign in to the Loan Officer Workspace to complete review, KYC, and CIBIL verification.");

        var updated = await _loanApplicationRepository.GetByIdAsync(applicationId);
        return _mapper.Map<OfficerApplicationDetailDto>(updated!);
    }

    public async Task<ReviewActionResponseDto> SubmitReviewAsync(
        int applicationId,
        SubmitReviewDto request)
    {
        var application = await GetApplicationAndValidateOfficerAsync(
            applicationId,
            request.OfficerId);

        var reviewableStatuses = new[]
        {
            LoanApplicationStatuses.Assigned,
            LoanApplicationStatuses.UnderReview
        };

        if (!reviewableStatuses.Contains(application.Status))
        {
            throw new InvalidOperationException(
                $"Application cannot be reviewed in status '{application.Status}'.");
        }

        application.Status = LoanApplicationStatuses.UnderReview;
        await _loanApplicationRepository.SaveChangesAsync();

        return new ReviewActionResponseDto
        {
            ApplicationId = application.ApplicationId,
            OfficerId = request.OfficerId,
            Status = application.Status,
            Remarks = request.Remarks?.Trim(),
            Message = "Application is now under review."
        };
    }

    public async Task<CibilKycSummaryDto> VerifyKycAsync(
        int applicationId,
        VerifyKycDto request)
    {
        var application = await GetApplicationAndValidateOfficerAsync(
            applicationId,
            request.OfficerId);

        var allowedStatuses = new[]
        {
            LoanApplicationStatuses.Assigned,
            LoanApplicationStatuses.UnderReview,
            LoanApplicationStatuses.KycVerified
        };

        if (!allowedStatuses.Contains(application.Status))
        {
            throw new InvalidOperationException(
                $"KYC cannot be verified in status '{application.Status}'.");
        }

        var submittedPan = request.PanNumber.Trim().ToUpperInvariant();
        var customerPan = application.Customer.PanNumber.Trim().ToUpperInvariant();
        var isMatch = submittedPan == customerPan;

        var cibilRecord = await _loanOfficerRepository
            .GetCibilByApplicationIdForUpdateAsync(applicationId);

        if (cibilRecord is null)
        {
            cibilRecord = new CibilDetails
            {
                ApplicationId = application.ApplicationId,
                CustomerId = application.CustomerId,
                FullName = application.Customer.FullName,
                Income = application.MonthlyIncome,
                PanNumber = submittedPan,
                AadhaarNumber = string.IsNullOrWhiteSpace(request.AadhaarNumber)
                    ? null
                    : request.AadhaarNumber.Trim(),
                KycStatus = isMatch ? KycStatuses.Verified : KycStatuses.Failed
            };

            await _loanOfficerRepository.AddCibilAsync(cibilRecord);
        }
        else
        {
            cibilRecord.PanNumber = submittedPan;
            cibilRecord.AadhaarNumber = string.IsNullOrWhiteSpace(request.AadhaarNumber)
                ? cibilRecord.AadhaarNumber
                : request.AadhaarNumber.Trim();
            cibilRecord.KycStatus = isMatch ? KycStatuses.Verified : KycStatuses.Failed;
        }

        application.Status = isMatch
            ? LoanApplicationStatuses.KycVerified
            : LoanApplicationStatuses.UnderReview;

        if (isMatch)
        {
            await _notificationRepository.AddAsync(new Notification
            {
                ApplicationId = application.ApplicationId,
                NotificationMessage = $"KYC verification is complete for your {application.LoanProduct.ProductName} application.",
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            });
        }

        await _loanOfficerRepository.SaveChangesAsync();

        if (isMatch)
        {
            await _emailService.SendNotificationEmailAsync(
                GetCustomerEmail(application.Customer),
                application.Customer.FullName,
                $"LoanVerse — KYC Verified for Your {application.LoanProduct.ProductName}",
                "KYC Verification Complete",
                $"Your KYC verification for your {application.LoanProduct.ProductName} application has been completed successfully.",
                "KYC Verified",
                new[] { ("Loan Product", application.LoanProduct.ProductName) });
        }

        return _mapper.Map<CibilKycSummaryDto>(cibilRecord);
    }

    public async Task<CibilKycSummaryDto> CheckCibilAsync(
        int applicationId,
        CheckCibilDto request)
    {
        var application = await GetApplicationAndValidateOfficerAsync(
            applicationId,
            request.OfficerId);

        var allowedStatuses = new[]
        {
            LoanApplicationStatuses.Assigned,
            LoanApplicationStatuses.UnderReview,
            LoanApplicationStatuses.KycVerified
        };

        if (!allowedStatuses.Contains(application.Status))
        {
            throw new InvalidOperationException(
                $"CIBIL check cannot be performed in status '{application.Status}'.");
        }

        var score = CalculateMockCibilScore(
            application.MonthlyIncome,
            request.ExistingObligations,
            application.Customer.PanNumber);

        var cibilRecord = await _loanOfficerRepository
            .GetCibilByApplicationIdForUpdateAsync(applicationId);

        if (cibilRecord is null)
        {
            cibilRecord = new CibilDetails
            {
                ApplicationId = application.ApplicationId,
                CustomerId = application.CustomerId,
                FullName = application.Customer.FullName,
                PanNumber = application.Customer.PanNumber,
                Income = application.MonthlyIncome,
                KycStatus = KycStatuses.Pending,
                ExistingObligations = request.ExistingObligations,
                CibilScore = score
            };

            await _loanOfficerRepository.AddCibilAsync(cibilRecord);
        }
        else
        {
            cibilRecord.Income = application.MonthlyIncome;
            cibilRecord.ExistingObligations = request.ExistingObligations;
            cibilRecord.CibilScore = score;
        }

        await _loanOfficerRepository.SaveChangesAsync();

        return _mapper.Map<CibilKycSummaryDto>(cibilRecord);
    }

    public async Task<ReviewActionResponseDto> SubmitRecommendationAsync(
        int applicationId,
        SubmitRecommendationDto request)
    {
        var application = await GetApplicationAndValidateOfficerAsync(
            applicationId,
            request.OfficerId);

        var allowedStatuses = new[]
        {
            LoanApplicationStatuses.UnderReview,
            LoanApplicationStatuses.KycVerified
        };

        if (!allowedStatuses.Contains(application.Status))
        {
            throw new InvalidOperationException(
                $"Recommendation cannot be submitted in status '{application.Status}'.");
        }

        if (application.CibilDetails is null ||
            application.CibilDetails.KycStatus != KycStatuses.Verified)
        {
            throw new InvalidOperationException(
                "KYC verification must be completed and verified before submitting a recommendation.");
        }

        if (!application.CibilDetails.CibilScore.HasValue)
        {
            throw new InvalidOperationException(
                "CIBIL check must be completed before submitting a recommendation.");
        }

        var approve = request.Recommendation.Trim().Equals(
            "Approve", StringComparison.OrdinalIgnoreCase);

        application.Status = approve
            ? LoanApplicationStatuses.RecommendedForApproval
            : LoanApplicationStatuses.RecommendedForRejection;

        await _notificationRepository.AddAsync(new Notification
        {
            ApplicationId = application.ApplicationId,
            NotificationMessage = $"Officer review completed for your {application.LoanProduct.ProductName} application. It is now awaiting Admin decision.",
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });

        await _loanApplicationRepository.SaveChangesAsync();

        await _emailService.SendNotificationEmailAsync(
            GetCustomerEmail(application.Customer),
            application.Customer.FullName,
            $"LoanVerse — Review Completed for Your {application.LoanProduct.ProductName}",
            "Review Complete",
            $"Our loan officer has completed reviewing your {application.LoanProduct.ProductName} application. It is now awaiting final Admin decision.",
            "Pending Final Decision",
            new[] { ("Loan Product", application.LoanProduct.ProductName) });

        await _emailService.NotifyAdminsAsync(
            $"LoanVerse — {application.LoanProduct.ProductName} Ready for Decision",
            "Officer Recommendation Submitted",
            $"{application.AssignedOfficer?.FullName ?? "Loan Officer"} recommended {(approve ? "APPROVAL" : "REJECTION")} for {application.Customer.FullName}'s {application.LoanProduct.ProductName} application.",
            approve ? "Recommended: Approve" : "Recommended: Reject",
            new[]
            {
                ("Customer", application.Customer.FullName),
                ("Loan Product", application.LoanProduct.ProductName),
                ("Requested Amount", $"₹{application.RequestedAmount:N2}"),
                ("CIBIL Score", application.CibilDetails.CibilScore?.ToString() ?? "—"),
                ("Remarks", request.Remarks?.Trim() ?? "—")
            });

        return new ReviewActionResponseDto
        {
            ApplicationId = application.ApplicationId,
            OfficerId = request.OfficerId,
            Status = application.Status,
            Remarks = request.Remarks?.Trim(),
            Message = approve
                ? "Application recommended for approval."
                : "Application recommended for rejection."
        };
    }

    private async Task<LoanApplication> GetApplicationAndValidateOfficerAsync(
        int applicationId,
        int officerId)
    {
        var application = await _loanApplicationRepository
            .GetByIdForUpdateAsync(applicationId);

        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {applicationId} was not found.");
        }

        var officer = await _loanOfficerRepository.GetOfficerByIdAsync(officerId);
        if (officer is null)
        {
            throw new KeyNotFoundException(
                $"Loan officer with ID {officerId} was not found.");
        }

        if (officer.AccountStatus != EmployeeAccountStatuses.Active)
        {
            throw new InvalidOperationException(
                $"Loan officer '{officer.FullName}' is inactive.");
        }

        if (application.AssignedOfficerId != officerId)
        {
            throw new UnauthorizedAccessException(
                "Only the assigned loan officer can perform this action.");
        }

        return application;
    }

    private static int CalculateMockCibilScore(
        decimal monthlyIncome,
        decimal existingObligations,
        string panNumber)
    {
        var score = 680;

        if (monthlyIncome >= 100000m) score += 70;
        else if (monthlyIncome >= 60000m) score += 45;
        else if (monthlyIncome >= 30000m) score += 20;
        else score -= 20;

        if (monthlyIncome > 0)
        {
            var obligationRatio = existingObligations / monthlyIncome;
            if (obligationRatio == 0m) score += 40;
            else if (obligationRatio <= 0.30m) score += 20;
            else if (obligationRatio <= 0.50m) score -= 20;
            else score -= 60;
        }

        var panOffset = Math.Abs(panNumber.Sum(c => (int)c) % 31) - 15;
        score += panOffset;

        return Math.Clamp(score, 300, 900);
    }

    private static string? GetCustomerEmail(Customer customer)
    {
        return string.IsNullOrWhiteSpace(customer.RegisteredEmail)
            ? customer.User?.Email
            : customer.RegisteredEmail;
    }
}
