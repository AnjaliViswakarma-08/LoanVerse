namespace LoanVerse.DTOs.LoanApplication;

public class CalculateEmiRequestDto
{
    public decimal PrincipalAmount { get; set; }

    public decimal AnnualInterestRate { get; set; }

    public int TenureMonths { get; set; }
}
