using FluentValidation;
using LoanVerse.DTOs.Feedback;

namespace LoanVerse.Validators;

public class CreateFeedbackValidator : AbstractValidator<CreateFeedbackDto>
{
    public CreateFeedbackValidator()
    {
        RuleFor(x => x.CustomerId)
            .GreaterThan(0)
            .WithMessage("Customer ID must be greater than zero.");

        RuleFor(x => x.Suggestion)
            .NotEmpty()
            .WithMessage("Suggestion is required.")
            .MaximumLength(1000)
            .WithMessage("Suggestion cannot exceed 1000 characters.");
    }
}
