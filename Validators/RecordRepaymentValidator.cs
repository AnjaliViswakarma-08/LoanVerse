using FluentValidation;
using LoanVerse.DTOs.Repayment;

namespace LoanVerse.Validators;

public class RecordRepaymentValidator : AbstractValidator<RecordRepaymentDto>
{
    public RecordRepaymentValidator()
    {
        RuleFor(x => x.ApplicationId)
            .GreaterThan(0)
            .WithMessage("Application ID must be greater than zero.");

        RuleFor(x => x.RepaymentAmount)
            .GreaterThan(0)
            .WithMessage("Repayment amount must be greater than zero.");
    }
}
