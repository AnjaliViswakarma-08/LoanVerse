using AutoMapper;
using LoanVerse.Constants;
using LoanVerse.DTOs.LoanApplication;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;

namespace LoanVerse.Services;

public class LoanApplicationService : ILoanApplicationService
{
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly ILoanProductRepository _loanProductRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IEmailService _emailService;
    private readonly IMapper _mapper;

    public LoanApplicationService(
        ILoanApplicationRepository loanApplicationRepository,
        ICustomerRepository customerRepository,
        ILoanProductRepository loanProductRepository,
        INotificationRepository notificationRepository,
        IEmailService emailService,
        IMapper mapper)
    {
        _loanApplicationRepository = loanApplicationRepository;
        _customerRepository = customerRepository;
        _loanProductRepository = loanProductRepository;
        _notificationRepository = notificationRepository;
        _emailService = emailService;
        _mapper = mapper;
    }

    public async Task<LoanApplicationResponseDto> SubmitApplicationAsync(
        CreateLoanApplicationDto request)
    {
        var customer = await _customerRepository.GetCustomerByIdAsync(request.CustomerId);
        if (customer is null)
        {
            throw new KeyNotFoundException(
                $"Customer with ID {request.CustomerId} was not found.");
        }

        var product = await _loanProductRepository.GetByIdAsync(request.ProductId);
        if (product is null)
        {
            throw new KeyNotFoundException(
                $"Loan product with ID {request.ProductId} was not found.");
        }

        if (!product.IsActive)
        {
            throw new InvalidOperationException(
                $"Loan product '{product.ProductName}' is currently inactive and cannot accept new applications.");
        }

        ValidateRequestedAmount(request.RequestedAmount, product);

        if (await _loanApplicationRepository.HasActiveApplicationForProductAsync(
                request.CustomerId,
                request.ProductId))
        {
            throw new InvalidOperationException(
                $"Customer already has an active application for '{product.ProductName}'.");
        }

        var application = _mapper.Map<LoanApplication>(request);
        application.LoanPurpose = request.LoanPurpose.Trim();
        application.Status = LoanApplicationStatuses.Submitted;
        application.EmiAmount = CalculateMonthlyEmi(
            request.RequestedAmount,
            product.InterestRate,
            request.TenureMonths);

        await _loanApplicationRepository.AddAsync(application);
        await _loanApplicationRepository.SaveChangesAsync();

        await _notificationRepository.AddAsync(new Notification
        {
            ApplicationId = application.ApplicationId,
            NotificationMessage = $"Your {product.ProductName} application has been submitted.",
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });
        await _notificationRepository.SaveChangesAsync();

        var created = await _loanApplicationRepository.GetByIdAsync(application.ApplicationId);

        var customerEmail = string.IsNullOrWhiteSpace(created!.Customer.RegisteredEmail)
            ? created.Customer.User?.Email
            : created.Customer.RegisteredEmail;

        var details = new[]
        {
            ("Loan Product", product.ProductName),
            ("Requested Amount", $"₹{created.RequestedAmount:N2}"),
            ("Tenure", $"{created.TenureMonths} months"),
            ("Estimated EMI", created.EmiAmount.HasValue ? $"₹{created.EmiAmount.Value:N2}" : "—")
        };

        await _emailService.SendNotificationEmailAsync(
            customerEmail,
            created.Customer.FullName,
            $"LoanVerse — {product.ProductName} Application Submitted",
            "Application Received",
            $"Your {product.ProductName} application has been submitted successfully and is awaiting officer assignment.",
            "Submitted",
            details);

        await _emailService.NotifyAdminsAsync(
            $"LoanVerse — New {product.ProductName} Application",
            "New Loan Application Submitted",
            $"{created.Customer.FullName} submitted a new {product.ProductName} application.",
            "Action Needed",
            new[]
            {
                ("Customer", created.Customer.FullName),
                ("Loan Product", product.ProductName),
                ("Requested Amount", $"₹{created.RequestedAmount:N2}"),
                ("Monthly Income", $"₹{created.MonthlyIncome:N2}")
            });

        return _mapper.Map<LoanApplicationResponseDto>(created);
    }

    public async Task<List<LoanApplicationResponseDto>> GetAllApplicationsAsync()
    {
        var applications = await _loanApplicationRepository.GetAllAsync();
        return _mapper.Map<List<LoanApplicationResponseDto>>(applications);
    }

    public async Task<LoanApplicationResponseDto?> GetApplicationByIdAsync(
        int applicationId)
    {
        var application = await _loanApplicationRepository.GetByIdAsync(applicationId);

        if (application is null)
        {
            return null;
        }

        return _mapper.Map<LoanApplicationResponseDto>(application);
    }

    public async Task<List<LoanApplicationResponseDto>> GetApplicationsByCustomerIdAsync(
        int customerId)
    {
        var customer = await _customerRepository.GetCustomerByIdAsync(customerId);
        if (customer is null)
        {
            throw new KeyNotFoundException(
                $"Customer with ID {customerId} was not found.");
        }

        var applications = await _loanApplicationRepository.GetByCustomerIdAsync(customerId);
        return _mapper.Map<List<LoanApplicationResponseDto>>(applications);
    }

    public async Task<LoanApplicationResponseDto?> UpdateApplicationAsync(
        int applicationId,
        UpdateLoanApplicationDto request)
    {
        var application = await _loanApplicationRepository
            .GetByIdForUpdateAsync(applicationId);

        if (application is null)
        {
            return null;
        }

        if (application.Status != LoanApplicationStatuses.Submitted)
        {
            throw new InvalidOperationException(
                $"Only applications with status '{LoanApplicationStatuses.Submitted}' can be updated. Current status: '{application.Status}'.");
        }

        var product = await _loanProductRepository.GetByIdAsync(request.ProductId);
        if (product is null)
        {
            throw new KeyNotFoundException(
                $"Loan product with ID {request.ProductId} was not found.");
        }

        if (!product.IsActive)
        {
            throw new InvalidOperationException(
                $"Loan product '{product.ProductName}' is currently inactive.");
        }

        ValidateRequestedAmount(request.RequestedAmount, product);

        if (application.ProductId != request.ProductId &&
            await _loanApplicationRepository.HasActiveApplicationForProductAsync(
                application.CustomerId,
                request.ProductId,
                excludeApplicationId: applicationId))
        {
            throw new InvalidOperationException(
                $"Customer already has an active application for '{product.ProductName}'.");
        }

        _mapper.Map(request, application);
        application.LoanPurpose = request.LoanPurpose.Trim();
        application.EmiAmount = CalculateMonthlyEmi(
            request.RequestedAmount,
            product.InterestRate,
            request.TenureMonths);

        await _loanApplicationRepository.SaveChangesAsync();

        var updated = await _loanApplicationRepository.GetByIdAsync(applicationId);
        return _mapper.Map<LoanApplicationResponseDto>(updated!);
    }

    public async Task<LoanApplicationStatusDto?> CancelApplicationAsync(
        int applicationId)
    {
        var application = await _loanApplicationRepository
            .GetByIdForUpdateAsync(applicationId);

        if (application is null)
        {
            return null;
        }

        if (!LoanApplicationStatuses.CancellableStatuses.Contains(application.Status))
        {
            throw new InvalidOperationException(
                $"Application cannot be cancelled in status '{application.Status}'.");
        }

        application.Status = LoanApplicationStatuses.Cancelled;
        await _loanApplicationRepository.SaveChangesAsync();

        return _mapper.Map<LoanApplicationStatusDto>(application);
    }

    public async Task<LoanApplicationStatusDto?> GetApplicationStatusAsync(
        int applicationId)
    {
        var application = await _loanApplicationRepository.GetByIdAsync(applicationId);

        if (application is null)
        {
            return null;
        }

        return _mapper.Map<LoanApplicationStatusDto>(application);
    }

    public CalculateEmiResponseDto CalculateEmi(CalculateEmiRequestDto request)
    {
        var monthlyEmi = CalculateMonthlyEmi(
            request.PrincipalAmount,
            request.AnnualInterestRate,
            request.TenureMonths);

        var totalPayment = Math.Round(
            monthlyEmi * request.TenureMonths,
            2,
            MidpointRounding.AwayFromZero);

        var totalInterest = Math.Round(
            totalPayment - request.PrincipalAmount,
            2,
            MidpointRounding.AwayFromZero);

        return new CalculateEmiResponseDto
        {
            PrincipalAmount = request.PrincipalAmount,
            AnnualInterestRate = request.AnnualInterestRate,
            TenureMonths = request.TenureMonths,
            MonthlyEmi = monthlyEmi,
            TotalPayment = totalPayment,
            TotalInterest = totalInterest
        };
    }

    private static void ValidateRequestedAmount(
        decimal requestedAmount,
        LoanProduct product)
    {
        if (requestedAmount < product.MinimumAmount ||
            requestedAmount > product.MaximumAmount)
        {
            throw new ArgumentException(
                $"Requested amount must be between {product.MinimumAmount:N2} and {product.MaximumAmount:N2} for '{product.ProductName}'.");
        }
    }

    private static decimal CalculateMonthlyEmi(
        decimal principal,
        decimal annualInterestRate,
        int tenureMonths)
    {
        if (annualInterestRate == 0)
        {
            return Math.Round(
                principal / tenureMonths,
                2,
                MidpointRounding.AwayFromZero);
        }

        var monthlyRate = (double)(annualInterestRate / 12m / 100m);
        var compoundFactor = Math.Pow(1 + monthlyRate, tenureMonths);
        var emi = (double)principal * monthlyRate * compoundFactor / (compoundFactor - 1);

        return Math.Round((decimal)emi, 2, MidpointRounding.AwayFromZero);
    }
}
