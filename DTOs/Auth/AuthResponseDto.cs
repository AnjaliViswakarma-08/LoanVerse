namespace LoanVerse.DTOs.Auth;

public class AuthResponseDto
{
    public string AccessToken { get; set; } = string.Empty;

    public string RefreshToken { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public int UserOrEmployeeId { get; set; }

    public int? CustomerId { get; set; }

    public int? EmployeeId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    // "Customer", "LoanOfficer", or "Admin"
    public string Role { get; set; } = string.Empty;

    // Frontend RBAC dashboard route for immediate post-login redirect
    public string RedirectUrl { get; set; } = string.Empty;
}
