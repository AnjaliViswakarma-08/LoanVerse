using FluentValidation;
using LoanVerse.DTOs.Customer;

namespace LoanVerse.Validators;

public class UpdateCustomerValidator : AbstractValidator<UpdateCustomerDto>
{
    public UpdateCustomerValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty()
            .WithMessage("Full name is required.")
            .MaximumLength(100)
            .WithMessage("Full name cannot exceed 100 characters.");

        RuleFor(x => x.DateOfBirth)
            .NotNull()
            .WithMessage("Date of birth is required.")
            .Must(dob => dob == null ||
                dob.Value <= DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("Date of birth cannot be in the future.");

        RuleFor(x => x.RegisteredEmail)
            .EmailAddress()
            .WithMessage("Enter a valid email address.")
            .MaximumLength(150)
            .When(x => !string.IsNullOrWhiteSpace(x.RegisteredEmail));

        RuleFor(x => x.RegisteredMobile)
            .Matches(@"^[6-9][0-9]{9}$")
            .WithMessage("Enter a valid 10-digit Indian mobile number.")
            .When(x => !string.IsNullOrWhiteSpace(x.RegisteredMobile));

        RuleFor(x => x.ResidentialAddress)
            .MaximumLength(300)
            .WithMessage("Residential address cannot exceed 300 characters.");
    }
}
