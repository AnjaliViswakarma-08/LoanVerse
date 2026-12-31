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
}
