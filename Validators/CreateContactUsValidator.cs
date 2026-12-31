using FluentValidation;
using LoanVerse.DTOs.ContactUs;

namespace LoanVerse.Validators;

public class CreateContactUsValidator : AbstractValidator<CreateContactUsDto>
{
    public CreateContactUsValidator()
    {
        RuleFor(x => x.ApplicationId)
            .GreaterThan(0)
            .WithMessage("Application ID must be greater than zero.");

        RuleFor(x => x.Subject)
            .NotEmpty()
            .WithMessage("Subject is required.")
            .MaximumLength(200)
            .WithMessage("Subject cannot exceed 200 characters.");

        RuleFor(x => x.Description)
            .NotEmpty()
            .WithMessage("Description is required.")
            .MaximumLength(2000)
            .WithMessage("Description cannot exceed 2000 characters.");
    }
}
