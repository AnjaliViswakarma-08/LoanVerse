using FluentValidation;
using LoanVerse.DTOs.LoanOfficer;

namespace LoanVerse.Validators;

public class VerifyKycValidator : AbstractValidator<VerifyKycDto>
{
    public VerifyKycValidator()
    {
        RuleFor(x => x.OfficerId)
            .GreaterThan(0)
            .WithMessage("Officer ID must be greater than zero.");

        RuleFor(x => x.PanNumber)
            .NotEmpty()
            .WithMessage("PAN number is required.")
            .Matches(@"^[A-Za-z]{5}[0-9]{4}[A-Za-z]$")
            .WithMessage("Enter a valid PAN number format.");

        RuleFor(x => x.AadhaarNumber)
            .Matches(@"^[0-9]{12}$")
            .WithMessage("Enter a valid 12-digit mock Aadhaar number.")
            .When(x => !string.IsNullOrWhiteSpace(x.AadhaarNumber));
    }
}
