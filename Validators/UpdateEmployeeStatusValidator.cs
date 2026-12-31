using FluentValidation;
using LoanVerse.Constants;
using LoanVerse.DTOs.Admin;

namespace LoanVerse.Validators;

public class UpdateEmployeeStatusValidator : AbstractValidator<UpdateEmployeeStatusDto>
{
    public UpdateEmployeeStatusValidator()
    {
        RuleFor(x => x.AccountStatus)
            .NotEmpty()
            .WithMessage("Account status is required.")
            .Must(status => EmployeeAccountStatuses.ValidStatuses
                .Contains(status.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Account status must be 'Active' or 'Inactive'.");
    }
}
