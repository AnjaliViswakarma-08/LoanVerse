namespace LoanVerse.DTOs.Admin;

public class EmployeeResponseDto
{
    public int EmployeeId { get; set; }

    public string Role { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string AccountStatus { get; set; } = string.Empty;
}
