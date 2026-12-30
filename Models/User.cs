namespace LoanVerse.Models;

public class User
{
    public int UserId { get; set; }

    public int CustomerId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public string PasswordHash { get; set; } = string.Empty;

    // Navigation properties
    public Customer Customer { get; set; } = null!;

    public ICollection<Otp> Otps { get; set; } = new List<Otp>();
}