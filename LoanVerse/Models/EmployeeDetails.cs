namespace LoanVerse.Models;

public class EmployeeDetails
{
    public int EmployeeId { get; set; }

    public string Role { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string AccountStatus { get; set; } = string.Empty;

    public ICollection<LoanApplication> LoanApplications { get; set; }
        = new List<LoanApplication>();
}