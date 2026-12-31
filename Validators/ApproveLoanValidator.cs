using FluentValidation;
using LoanVerse.DTOs.LoanApproval;

namespace LoanVerse.Validators;

public class ApproveLoanValidator : AbstractValidator<ApproveLoanDto>
{
    public ApproveLoanValidator()
    {
        RuleFor(x => x.SanctionedLoanAmount)
            .GreaterThan(0)
            .WithMessage("Sanctioned loan amount must be greater than zero.");

        RuleFor(x => x.Remarks)
            .MaximumLength(500)
            .WithMessage("Remarks cannot exceed 500 characters.");
    }
}
