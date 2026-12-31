using FluentValidation;
using LoanVerse.DTOs.LoanApproval;

namespace LoanVerse.Validators;

public class CustomerDecisionValidator : AbstractValidator<CustomerDecisionDto>
{
    public CustomerDecisionValidator()
    {
        RuleFor(x => x.Decision)
            .NotEmpty()
            .WithMessage("Decision is required.")
            .Must(d =>
                d.Trim().Equals("Accept", StringComparison.OrdinalIgnoreCase) ||
                d.Trim().Equals("Reject", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Decision must be 'Accept' or 'Reject'.");

        RuleFor(x => x.Remarks)
            .MaximumLength(500)
            .WithMessage("Remarks cannot exceed 500 characters.");
    }
}
