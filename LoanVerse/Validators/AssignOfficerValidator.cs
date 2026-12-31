using FluentValidation;
using LoanVerse.DTOs.LoanOfficer;

namespace LoanVerse.Validators;

public class AssignOfficerValidator : AbstractValidator<AssignOfficerDto>
{
    public AssignOfficerValidator()
    {
        RuleFor(x => x.OfficerId)
            .GreaterThan(0)
            .WithMessage("Officer ID must be greater than zero.");
    }
}
