using FluentValidation;
using LoanVerse.Constants;
using LoanVerse.DTOs.Admin;

namespace LoanVerse.Validators;

public class CreateEmployeeValidator : AbstractValidator<CreateEmployeeDto>
{
    public CreateEmployeeValidator()
    {
        RuleFor(x => x.Role)
            .NotEmpty()
            .WithMessage("Role is required.")
            .Must(role =>
                role.Trim().Equals(EmployeeRoles.Admin, StringComparison.OrdinalIgnoreCase) ||
                role.Trim().Equals(EmployeeRoles.LoanOfficer, StringComparison.OrdinalIgnoreCase))
            .WithMessage("Role must be 'Admin' or 'LoanOfficer'.");

        RuleFor(x => x.FullName)
            .NotEmpty()
            .WithMessage("Full name is required.")
            .MaximumLength(100)
            .WithMessage("Full name cannot exceed 100 characters.");

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(150);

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

        RuleFor(x => x.AccountStatus)
            .NotEmpty()
            .Must(status => EmployeeAccountStatuses.ValidStatuses
                .Contains(status.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Account status must be 'Active' or 'Inactive'.");
    }
}
