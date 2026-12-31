using FluentValidation;
using LoanVerse.Constants;
using LoanVerse.DTOs.LoanOfficer;

namespace LoanVerse.Validators;

public class UpdateOfficerStatusValidator : AbstractValidator<UpdateOfficerStatusDto>
{
    public UpdateOfficerStatusValidator()
    {
        RuleFor(x => x.AccountStatus)
            .NotEmpty()
            .WithMessage("Account status is required.")
            .Must(status => EmployeeAccountStatuses.ValidStatuses
                .Contains(status.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Account status must be 'Active' or 'Inactive'.");
    }
}
