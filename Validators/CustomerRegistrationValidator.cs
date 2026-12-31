
using FluentValidation;
using LoanVerse.DTOs.Customer;

namespace LoanVerse.Validators;

public class CustomerRegistrationValidator
    : AbstractValidator<CustomerRegistrationDto>
{
    public CustomerRegistrationValidator()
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

        RuleFor(x => x.PanNumber)
            .NotEmpty()
            .WithMessage("PAN number is required.")
            .Matches(@"^[A-Z]{5}[0-9]{4}[A-Z]$")
            .WithMessage("Enter a valid PAN number.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(150);

        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .Matches(@"^[6-9][0-9]{9}$")
            .WithMessage("Enter a valid 10-digit Indian mobile number.");

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .Matches(@"[A-Z]")
            .WithMessage("Password must contain at least one uppercase letter.")
            .Matches(@"[a-z]")
            .WithMessage("Password must contain at least one lowercase letter.")
            .Matches(@"[0-9]")
            .WithMessage("Password must contain at least one digit.")
            .Matches(@"[^a-zA-Z0-9]")
            .WithMessage("Password must contain at least one special character.");

        RuleFor(x => x.RegisteredEmail)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.RegisteredEmail));

        RuleFor(x => x.RegisteredMobile)
            .Matches(@"^[6-9][0-9]{9}$")
            .When(x => !string.IsNullOrWhiteSpace(x.RegisteredMobile));

        RuleFor(x => x.ResidentialAddress)
            .MaximumLength(300);
    }
}
