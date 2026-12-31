using FluentValidation;
using LoanVerse.DTOs.LoanProduct;

namespace LoanVerse.Validators;

public class UpdateLoanProductValidator : AbstractValidator<UpdateLoanProductDto>
{
    public UpdateLoanProductValidator()
    {
        RuleFor(x => x.ProductName)
            .NotEmpty()
            .WithMessage("Product name is required.")
            .MaximumLength(100)
            .WithMessage("Product name cannot exceed 100 characters.");

        RuleFor(x => x.InterestRate)
            .GreaterThan(0)
            .WithMessage("Interest rate must be greater than 0.")
            .LessThanOrEqualTo(100)
            .WithMessage("Interest rate cannot exceed 100%.");

        RuleFor(x => x.MinimumAmount)
            .GreaterThan(0)
            .WithMessage("Minimum loan amount must be greater than 0.");

        RuleFor(x => x.MaximumAmount)
            .GreaterThan(0)
            .WithMessage("Maximum loan amount must be greater than 0.")
            .GreaterThanOrEqualTo(x => x.MinimumAmount)
            .WithMessage("Maximum loan amount must be greater than or equal to minimum loan amount.");
    }
}
