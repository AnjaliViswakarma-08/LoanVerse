namespace LoanVerse.Models;

public class LoanProduct
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal InterestRate { get; set; }
    public decimal MinimumAmount { get; set; }
    public decimal MaximumAmount { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<LoanApplication> LoanApplications { get; set; }
        = new List<LoanApplication>();
}