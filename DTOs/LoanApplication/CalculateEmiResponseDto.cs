namespace LoanVerse.DTOs.LoanApplication;

public class CalculateEmiResponseDto
{
    public decimal PrincipalAmount { get; set; }

    public decimal AnnualInterestRate { get; set; }

    public int TenureMonths { get; set; }

    public decimal MonthlyEmi { get; set; }

    public decimal TotalPayment { get; set; }

    public decimal TotalInterest { get; set; }
}
