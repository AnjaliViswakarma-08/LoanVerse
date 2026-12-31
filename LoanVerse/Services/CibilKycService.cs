using AutoMapper;
using LoanVerse.Constants;
using LoanVerse.DTOs.CibilKyc;
using LoanVerse.DTOs.LoanOfficer;
using LoanVerse.Helpers;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;

namespace LoanVerse.Services;

public class CibilKycService : ICibilKycService
{
    private readonly ICibilKycRepository _cibilKycRepository;
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IMapper _mapper;

    public CibilKycService(
        ICibilKycRepository cibilKycRepository,
        ILoanApplicationRepository loanApplicationRepository,
        ICustomerRepository customerRepository,
        IMapper mapper)
    {
        _cibilKycRepository = cibilKycRepository;
        _loanApplicationRepository = loanApplicationRepository;
        _customerRepository = customerRepository;
        _mapper = mapper;
    }

    public async Task<CibilKycSummaryDto> CheckCibilAsync(CibilCheckRequestDto request)
    {
        var application = await _loanApplicationRepository
            .GetByIdAsync(request.ApplicationId);

        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {request.ApplicationId} was not found.");
        }

        var score = MockCreditScorer.CalculateCibilScore(
            application.MonthlyIncome,
            request.ExistingObligations,
            application.Customer.PanNumber);

        var record = await _cibilKycRepository
            .GetByApplicationIdForUpdateAsync(request.ApplicationId);

        if (record is null)
        {
            record = new CibilDetails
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

            await _cibilKycRepository.AddAsync(record);
        }
        else
        {
            record.Income = application.MonthlyIncome;
            record.ExistingObligations = request.ExistingObligations;
            record.CibilScore = score;
        }

        await _cibilKycRepository.SaveChangesAsync();
        return _mapper.Map<CibilKycSummaryDto>(record);
    }

    public async Task<List<CibilKycSummaryDto>> GetCustomerCibilHistoryAsync(
        int customerId)
    {
        var customer = await _customerRepository.GetCustomerByIdAsync(customerId);
        if (customer is null)
        {
            throw new KeyNotFoundException(
                $"Customer with ID {customerId} was not found.");
        }

        var records = await _cibilKycRepository.GetByCustomerIdAsync(customerId);
        return _mapper.Map<List<CibilKycSummaryDto>>(records);
    }

    public async Task<CibilKycSummaryDto?> GetApplicationCibilAsync(int applicationId)
    {
        var record = await _cibilKycRepository.GetByApplicationIdAsync(applicationId);
        return record is null ? null : _mapper.Map<CibilKycSummaryDto>(record);
    }

    public async Task<KycStatusResponseDto> VerifyKycAsync(KycVerifyRequestDto request)
    {
        var application = await _loanApplicationRepository
            .GetByIdAsync(request.ApplicationId);

        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {request.ApplicationId} was not found.");
        }

        var submittedPan = request.PanNumber.Trim().ToUpperInvariant();
        var customerPan = application.Customer.PanNumber.Trim().ToUpperInvariant();
        var isMatch = submittedPan == customerPan;

        var record = await _cibilKycRepository
            .GetByApplicationIdForUpdateAsync(request.ApplicationId);

        if (record is null)
        {
            record = new CibilDetails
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

            await _cibilKycRepository.AddAsync(record);
        }
        else
        {
            record.PanNumber = submittedPan;
            record.AadhaarNumber = string.IsNullOrWhiteSpace(request.AadhaarNumber)
                ? record.AadhaarNumber
                : request.AadhaarNumber.Trim();
            record.KycStatus = isMatch ? KycStatuses.Verified : KycStatuses.Failed;
        }

        await _cibilKycRepository.SaveChangesAsync();

        return new KycStatusResponseDto
        {
            ApplicationId = application.ApplicationId,
            CustomerId = application.CustomerId,
            PanNumber = record.PanNumber,
            AadhaarMasked = MockCreditScorer.MaskAadhaar(record.AadhaarNumber),
            KycStatus = record.KycStatus,
            ApplicationStatus = application.Status
        };
    }

    public async Task<KycStatusResponseDto> GetKycStatusAsync(int applicationId)
    {
        var application = await _loanApplicationRepository.GetByIdAsync(applicationId);
        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {applicationId} was not found.");
        }

        var record = await _cibilKycRepository.GetByApplicationIdAsync(applicationId);

        return new KycStatusResponseDto
        {
            ApplicationId = application.ApplicationId,
            CustomerId = application.CustomerId,
            PanNumber = record?.PanNumber ?? application.Customer.PanNumber,
            AadhaarMasked = MockCreditScorer.MaskAadhaar(record?.AadhaarNumber),
            KycStatus = record?.KycStatus ?? KycStatuses.Pending,
            ApplicationStatus = application.Status
        };
    }
}
