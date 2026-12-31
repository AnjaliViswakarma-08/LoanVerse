using FluentValidation;
using LoanVerse.DTOs.Notification;

namespace LoanVerse.Validators;

public class CreateNotificationValidator : AbstractValidator<CreateNotificationDto>
{
    public CreateNotificationValidator()
    {
        RuleFor(x => x.ApplicationId)
            .GreaterThan(0)
            .WithMessage("Application ID must be greater than zero.");

        RuleFor(x => x.NotificationMessage)
            .NotEmpty()
            .WithMessage("Notification message is required.")
            .MaximumLength(500)
            .WithMessage("Notification message cannot exceed 500 characters.");
    }
}
