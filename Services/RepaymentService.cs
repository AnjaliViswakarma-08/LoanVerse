using AutoMapper;
using LoanVerse.Constants;
using LoanVerse.DTOs.Repayment;
using LoanVerse.Helpers;
using LoanVerse.Models;
using LoanVerse.Repositories.Interfaces;
using LoanVerse.Services.Interfaces;

namespace LoanVerse.Services;

public class RepaymentService : IRepaymentService
{
    private readonly ILoanApplicationRepository _loanApplicationRepository;
    private readonly IRepaymentRepository _repaymentRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IEmailService _emailService;
    private readonly IMapper _mapper;

    private static readonly string[] ActiveLoanStatuses =
    {
        LoanApplicationStatuses.Disbursed,
        LoanApplicationStatuses.Closed
    };

    public RepaymentService(
        ILoanApplicationRepository loanApplicationRepository,
        IRepaymentRepository repaymentRepository,
        INotificationRepository notificationRepository,
        IEmailService emailService,
        IMapper mapper)
    {
        _loanApplicationRepository = loanApplicationRepository;
        _repaymentRepository = repaymentRepository;
        _notificationRepository = notificationRepository;
        _emailService = emailService;
        _mapper = mapper;
    }

    public async Task<List<EmiScheduleItemDto>> GetEmiScheduleAsync(int applicationId)
    {
        var application = await _loanApplicationRepository.GetByIdAsync(applicationId);
        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {applicationId} was not found.");
        }

        if (!ActiveLoanStatuses.Contains(application.Status))
        {
            throw new InvalidOperationException(
                $"EMI schedule is available only after disbursement. Current status: '{application.Status}'.");
        }

        await EnsureScheduleExistsAsync(application);

        var schedule = await _repaymentRepository.GetScheduleByApplicationIdAsync(applicationId);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var items = _mapper.Map<List<EmiScheduleItemDto>>(schedule);
        foreach (var item in items)
        {
            if (item.Status != "Paid" && item.DueDate < today)
            {
                item.Status = "Overdue";
                item.DaysOverdue = today.DayNumber - item.DueDate.DayNumber;
            }
        }

        return items;
    }

    public async Task<List<RepaymentResponseDto>> GetRepaymentHistoryAsync(int applicationId)
    {
        var application = await _loanApplicationRepository.GetByIdAsync(applicationId);
        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {applicationId} was not found.");
        }

        var repayments = await _repaymentRepository.GetRepaymentsByApplicationIdAsync(applicationId);
        return _mapper.Map<List<RepaymentResponseDto>>(repayments);
    }

    public async Task<RepaymentResponseDto> RecordRepaymentAsync(
        RecordRepaymentDto request)
    {
        var application = await _loanApplicationRepository
            .GetByIdForUpdateAsync(request.ApplicationId);

        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {request.ApplicationId} was not found.");
        }

        if (application.Status != LoanApplicationStatuses.Disbursed)
        {
            throw new InvalidOperationException(
                $"Repayments can only be recorded for disbursed loans. Current status: '{application.Status}'.");
        }

        var currentOutstanding = application.OutstandingAmount
            ?? application.SanctionedLoanAmount
            ?? 0m;

        if (request.RepaymentAmount > currentOutstanding)
        {
            throw new ArgumentException(
                $"Repayment amount ({request.RepaymentAmount:N2}) exceeds outstanding balance ({currentOutstanding:N2}).");
        }

        await EnsureScheduleExistsAsync(application);

        var paymentDate = request.RepaymentDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var newOutstanding = Math.Round(
            currentOutstanding - request.RepaymentAmount,
            2,
            MidpointRounding.AwayFromZero);

        var repayment = new Repayment
        {
            ApplicationId = application.ApplicationId,
            RepaymentAmount = request.RepaymentAmount,
            OutstandingAmount = newOutstanding,
            RepaymentDate = paymentDate
        };

        application.OutstandingAmount = newOutstanding;

        // First save generates repayment.RepaymentId so schedule rows can reference it.
        await _repaymentRepository.AddRepaymentAsync(repayment);
        await _repaymentRepository.SaveChangesAsync();

        var scheduleForUpdate = await _repaymentRepository
            .GetScheduleByApplicationIdForUpdateAsync(application.ApplicationId);

        var unpaidInstallments = scheduleForUpdate
            .Where(s => s.Status != "Paid")
            .OrderBy(s => s.InstallmentNumber)
            .ToList();

        var markedPaidCount = 0;

        if (newOutstanding == 0m)
        {
            foreach (var installment in unpaidInstallments)
            {
                installment.Status = "Paid";
                installment.PaidDate = paymentDate;
                installment.RepaymentId = repayment.RepaymentId;
                markedPaidCount++;
            }

            application.Status = LoanApplicationStatuses.Closed;
            application.NextEmiDate = null;
        }
        else
        {
            var remainingBudget = request.RepaymentAmount;

            foreach (var installment in unpaidInstallments)
            {
                if (remainingBudget >= installment.PrincipalComponent)
                {
                    installment.Status = "Paid";
                    installment.PaidDate = paymentDate;
                    installment.RepaymentId = repayment.RepaymentId;
                    remainingBudget -= installment.PrincipalComponent;
                    markedPaidCount++;
                }
                else
                {
                    break;
                }
            }

            var nextUnpaid = scheduleForUpdate
                .Where(s => s.Status != "Paid")
                .OrderBy(s => s.InstallmentNumber)
                .FirstOrDefault();

            application.NextEmiDate = nextUnpaid?.DueDate;
        }

        await _notificationRepository.AddAsync(new Notification
        {
            ApplicationId = application.ApplicationId,
            NotificationMessage = newOutstanding == 0m
                ? $"Final repayment of ₹{request.RepaymentAmount:N2} received for your {application.LoanProduct.ProductName}. Your loan is now CLOSED!"
                : $"Repayment of ₹{request.RepaymentAmount:N2} received for your {application.LoanProduct.ProductName}. Remaining balance: ₹{newOutstanding:N2}.",
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        });

        await _repaymentRepository.SaveChangesAsync();

        var customerEmail = string.IsNullOrWhiteSpace(application.Customer.RegisteredEmail)
            ? application.Customer.User?.Email
            : application.Customer.RegisteredEmail;

        var isClosed = newOutstanding == 0m;
        await _emailService.SendNotificationEmailAsync(
            customerEmail,
            application.Customer.FullName,
            isClosed
                ? $"LoanVerse — Congratulations! Your {application.LoanProduct.ProductName} Is Closed"
                : $"LoanVerse — Repayment Received ({application.LoanProduct.ProductName})",
            isClosed ? "Loan Closed Successfully!" : "Payment Received",
            isClosed
                ? $"We have received your final repayment for your {application.LoanProduct.ProductName}. Your loan is now fully repaid and closed."
                : $"Thank you! Your repayment for your {application.LoanProduct.ProductName} has been recorded.",
            isClosed ? "Closed" : "Paid",
            new[]
            {
                ("Loan Product", application.LoanProduct.ProductName),
                ("Amount Paid", $"₹{request.RepaymentAmount:N2}"),
                ("Payment Date", $"{paymentDate:dd MMM yyyy}"),
                ("Remaining Balance", $"₹{newOutstanding:N2}"),
                ("Next EMI Date", application.NextEmiDate.HasValue ? $"{application.NextEmiDate.Value:dd MMM yyyy}" : "—")
            });

        return new RepaymentResponseDto
        {
            RepaymentId = repayment.RepaymentId,
            ApplicationId = application.ApplicationId,
            CustomerName = application.Customer.FullName,
            RepaymentAmount = repayment.RepaymentAmount,
            OutstandingAmount = repayment.OutstandingAmount,
            RepaymentDate = repayment.RepaymentDate,
            ApplicationStatus = application.Status,
            NextEmiDate = application.NextEmiDate,
            InstallmentsMarkedPaid = markedPaidCount
        };
    }

    public async Task<OutstandingBalanceDto> GetOutstandingBalanceAsync(int applicationId)
    {
        var application = await _loanApplicationRepository.GetByIdAsync(applicationId);
        if (application is null)
        {
            throw new KeyNotFoundException(
                $"Loan application with ID {applicationId} was not found.");
        }

        if (!ActiveLoanStatuses.Contains(application.Status))
        {
            throw new InvalidOperationException(
                $"Outstanding balance is available only after disbursement. Current status: '{application.Status}'.");
        }

        await EnsureScheduleExistsAsync(application);

        var schedule = await _repaymentRepository.GetScheduleByApplicationIdAsync(applicationId);
        var totalPaid = await _repaymentRepository.GetTotalPaidAmountAsync(applicationId);

        return new OutstandingBalanceDto
        {
            ApplicationId = application.ApplicationId,
            CustomerName = application.Customer.FullName,
            ProductName = application.LoanProduct.ProductName,
            SanctionedLoanAmount = application.SanctionedLoanAmount,
            TotalPaidAmount = totalPaid,
            OutstandingAmount = application.OutstandingAmount,
            EmiAmount = application.EmiAmount,
            NextEmiDate = application.NextEmiDate,
            PaidInstallments = schedule.Count(s => s.Status == "Paid"),
            RemainingInstallments = schedule.Count(s => s.Status != "Paid"),
            ApplicationStatus = application.Status
        };
    }

    public async Task<List<OverdueInstallmentDto>> GetOverdueRepaymentsAsync()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var overdueRows = await _repaymentRepository.GetOverdueInstallmentsAsync(today);

        var result = _mapper.Map<List<OverdueInstallmentDto>>(overdueRows);
        foreach (var item in result)
        {
            item.DaysOverdue = today.DayNumber - item.DueDate.DayNumber;
        }

        return result;
    }

    public async Task<RepaymentResponseDto?> GetRepaymentByIdAsync(int repaymentId)
    {
        var repayment = await _repaymentRepository.GetRepaymentByIdAsync(repaymentId);
        return repayment is null ? null : _mapper.Map<RepaymentResponseDto>(repayment);
    }

    private async Task EnsureScheduleExistsAsync(LoanApplication application)
    {
        var hasSchedule = await _repaymentRepository
            .HasScheduleAsync(application.ApplicationId);

        if (hasSchedule)
        {
            return;
        }

        if (!application.SanctionedLoanAmount.HasValue ||
            application.SanctionedLoanAmount.Value <= 0)
        {
            return;
        }

        var firstDueDate = application.NextEmiDate
            ?? DateOnly.FromDateTime(DateTime.UtcNow).AddMonths(1);

        var schedule = EmiCalculator.GenerateSchedule(
            application.ApplicationId,
            application.SanctionedLoanAmount.Value,
            application.LoanProduct.InterestRate,
            application.TenureMonths,
            firstDueDate);

        await _repaymentRepository.AddEmiSchedulesAsync(schedule);
        await _repaymentRepository.SaveChangesAsync();
    }
}
