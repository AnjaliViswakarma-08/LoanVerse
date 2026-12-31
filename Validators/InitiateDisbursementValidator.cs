using FluentValidation;
using LoanVerse.DTOs.Disbursement;

namespace LoanVerse.Validators;

public class InitiateDisbursementValidator : AbstractValidator<InitiateDisbursementDto>
{
    private static readonly string[] ValidModes =
    {
        "NEFT",
        "RTGS",
        "IMPS",
        "BankTransfer"
    };

    public InitiateDisbursementValidator()
    {
        RuleFor(x => x.PaymentMode)
            .NotEmpty()
            .WithMessage("Payment mode is required.")
            .Must(mode => ValidModes.Contains(mode.Trim(), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Payment mode must be NEFT, RTGS, IMPS, or BankTransfer.");
    }
}
