using FluentValidation;
using LoanVerse.DTOs.LoanApplication;

namespace LoanVerse.Validators;

public class CalculateEmiValidator
    : AbstractValidator<CalculateEmiRequestDto>
{
    public CalculateEmiValidator()
    {
        RuleFor(x => x.PrincipalAmount)
            .GreaterThan(0)
            .WithMessage("Principal amount must be greater than zero.");

        RuleFor(x => x.AnnualInterestRate)
            .InclusiveBetween(0, 100)
            .WithMessage("Annual interest rate must be between 0% and 100%.");

        RuleFor(x => x.TenureMonths)
            .InclusiveBetween(1, 360)
            .WithMessage("Tenure must be between 1 and 360 months.");
    }
}
