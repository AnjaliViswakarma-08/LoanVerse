using FluentValidation;
using LoanVerse.DTOs.Auth;

namespace LoanVerse.Validators;

public class VerifyOtpValidator : AbstractValidator<VerifyOtpDto>
{
    public VerifyOtpValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(150);

        RuleFor(x => x.OtpCode)
            .NotEmpty()
            .Matches(@"^[0-9]{6}$")
            .WithMessage("OTP must be a 6-digit number.");
    }
}
