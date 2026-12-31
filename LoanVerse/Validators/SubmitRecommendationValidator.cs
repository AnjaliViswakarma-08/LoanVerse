using FluentValidation;
using LoanVerse.DTOs.LoanOfficer;

namespace LoanVerse.Validators;

public class SubmitRecommendationValidator : AbstractValidator<SubmitRecommendationDto>
{
    public SubmitRecommendationValidator()
    {
        RuleFor(x => x.OfficerId)
            .GreaterThan(0)
            .WithMessage("Officer ID must be greater than zero.");

        RuleFor(x => x.Recommendation)
            .NotEmpty()
            .WithMessage("Recommendation is required.")
            .Must(r =>
                r.Trim().Equals("Approve", StringComparison.OrdinalIgnoreCase) ||
                r.Trim().Equals("Reject", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Recommendation must be 'Approve' or 'Reject'.");

        RuleFor(x => x.Remarks)
            .MaximumLength(500)
            .WithMessage("Remarks cannot exceed 500 characters.");
    }
}
