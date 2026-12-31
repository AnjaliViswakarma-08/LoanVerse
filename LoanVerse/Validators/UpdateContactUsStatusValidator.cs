using FluentValidation;
using LoanVerse.DTOs.ContactUs;

namespace LoanVerse.Validators;

public class UpdateContactUsStatusValidator : AbstractValidator<UpdateContactUsStatusDto>
{
    public static readonly string[] ValidStatuses =
    {
        "Open",
        "InProgress",
        "Resolved",
        "Closed"
    };

    public UpdateContactUsStatusValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty()
            .WithMessage("Status is required.")
            .Must(s => ValidStatuses.Contains(s.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Status must be Open, InProgress, Resolved, or Closed.");
    }
}
