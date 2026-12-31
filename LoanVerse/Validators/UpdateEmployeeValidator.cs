using FluentValidation;
using LoanVerse.Constants;
using LoanVerse.DTOs.Admin;

namespace LoanVerse.Validators;

public class UpdateEmployeeValidator : AbstractValidator<UpdateEmployeeDto>
{
    public UpdateEmployeeValidator()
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
    }
}
