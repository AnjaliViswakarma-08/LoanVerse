using FluentValidation;
using LoanVerse.DTOs.LoanApproval;

namespace LoanVerse.Validators;

public class RejectLoanValidator : AbstractValidator<RejectLoanDto>
{
    public RejectLoanValidator()
    {
        RuleFor(x => x.Remarks)
            .MaximumLength(500)
            .WithMessage("Remarks cannot exceed 500 characters.");
    }
}
