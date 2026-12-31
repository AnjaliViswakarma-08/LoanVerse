using FluentValidation;
using LoanVerse.DTOs.LoanApplication;

namespace LoanVerse.Validators;

public class CreateLoanApplicationValidator
    : AbstractValidator<CreateLoanApplicationDto>
{
    public CreateLoanApplicationValidator()
    {
        RuleFor(x => x.CustomerId)
            .GreaterThan(0)
            .WithMessage("Customer ID must be greater than zero.");

        RuleFor(x => x.ProductId)
            .GreaterThan(0)
            .WithMessage("Product ID must be greater than zero.");

        RuleFor(x => x.RequestedAmount)
            .GreaterThan(0)
            .WithMessage("Requested amount must be greater than zero.");

        RuleFor(x => x.TenureMonths)
            .InclusiveBetween(1, 360)
            .WithMessage("Tenure must be between 1 and 360 months.");

        RuleFor(x => x.LoanPurpose)
            .NotEmpty()
            .WithMessage("Loan purpose is required.")
            .MaximumLength(500)
            .WithMessage("Loan purpose cannot exceed 500 characters.");

        RuleFor(x => x.MonthlyIncome)
            .GreaterThan(0)
            .WithMessage("Monthly income must be greater than zero.");
    }
}
