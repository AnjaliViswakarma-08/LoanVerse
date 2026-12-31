namespace LoanVerse.DTOs.Admin;

public class UpdateEmployeeDto
{
    // Allowed values: "Admin" or "LoanOfficer"
    public string Role { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}
