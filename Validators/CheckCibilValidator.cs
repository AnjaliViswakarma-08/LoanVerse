using FluentValidation;
using LoanVerse.DTOs.LoanOfficer;

namespace LoanVerse.Validators;

public class CheckCibilValidator : AbstractValidator<CheckCibilDto>
{
    public CheckCibilValidator()
    {
        RuleFor(x => x.OfficerId)
            .GreaterThan(0)
            .WithMessage("Officer ID must be greater than zero.");

        RuleFor(x => x.ExistingObligations)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Existing obligations cannot be negative.");
    }
}
