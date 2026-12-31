using FluentValidation;
using LoanVerse.DTOs.CibilKyc;

namespace LoanVerse.Validators;

public class CibilCheckRequestValidator : AbstractValidator<CibilCheckRequestDto>
{
    public CibilCheckRequestValidator()
    {
        RuleFor(x => x.ApplicationId)
            .GreaterThan(0)
            .WithMessage("Application ID must be greater than zero.");

        RuleFor(x => x.ExistingObligations)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Existing obligations cannot be negative.");
    }
}
