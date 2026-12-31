using LoanVerse.Models;

namespace LoanVerse.Helpers;

public static class EmiCalculator
{
    public static decimal CalculateMonthlyEmi(
        decimal principal,
        decimal annualInterestRate,
        int tenureMonths)
    {
        if (annualInterestRate == 0)
        {
            return Math.Round(
                principal / tenureMonths,
                2,
                MidpointRounding.AwayFromZero);
        }

        var monthlyRate = (double)(annualInterestRate / 12m / 100m);
        var compoundFactor = Math.Pow(1 + monthlyRate, tenureMonths);
        var emi = (double)principal * monthlyRate * compoundFactor / (compoundFactor - 1);

        return Math.Round((decimal)emi, 2, MidpointRounding.AwayFromZero);
    }

    public static List<EmiSchedule> GenerateSchedule(
        int applicationId,
        decimal principal,
        decimal annualInterestRate,
        int tenureMonths,
        DateOnly firstDueDate)
    {
        var schedule = new List<EmiSchedule>(tenureMonths);
        var standardEmi = CalculateMonthlyEmi(principal, annualInterestRate, tenureMonths);
        var monthlyRate = annualInterestRate / 12m / 100m;
        var remainingBalance = Math.Round(principal, 2, MidpointRounding.AwayFromZero);

        for (var i = 1; i <= tenureMonths; i++)
        {
            var interestComponent = Math.Round(
                remainingBalance * monthlyRate,
                2,
                MidpointRounding.AwayFromZero);

            decimal principalComponent;
            decimal emiAmount;

            if (i == tenureMonths)
            {
                // Final installment clears any rounding remainder so balance hits exactly 0.00.
                principalComponent = remainingBalance;
                emiAmount = principalComponent + interestComponent;
                remainingBalance = 0m;
            }
            else
            {
                principalComponent = standardEmi - interestComponent;
                if (principalComponent > remainingBalance)
                {
                    principalComponent = remainingBalance;
                    emiAmount = principalComponent + interestComponent;
                    remainingBalance = 0m;
                }
                else
                {
                    emiAmount = standardEmi;
                    remainingBalance = Math.Round(
                        remainingBalance - principalComponent,
                        2,
                        MidpointRounding.AwayFromZero);
                }
            }

            schedule.Add(new EmiSchedule
            {
                ApplicationId = applicationId,
                InstallmentNumber = i,
                DueDate = firstDueDate.AddMonths(i - 1),
                EmiAmount = emiAmount,
                PrincipalComponent = principalComponent,
                InterestComponent = interestComponent,
                RemainingBalance = remainingBalance,
                Status = "Pending"
            });
        }

        return schedule;
    }
}
