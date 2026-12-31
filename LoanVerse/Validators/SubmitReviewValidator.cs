using FluentValidation;
using LoanVerse.DTOs.LoanOfficer;

namespace LoanVerse.Validators;

public class SubmitReviewValidator : AbstractValidator<SubmitReviewDto>
{
    public SubmitReviewValidator()
    {
        RuleFor(x => x.OfficerId)
            .GreaterThan(0)
            .WithMessage("Officer ID must be greater than zero.");

        RuleFor(x => x.Remarks)
            .MaximumLength(500)
            .WithMessage("Remarks cannot exceed 500 characters.");
    }
}
