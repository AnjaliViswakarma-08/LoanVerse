namespace LoanVerse.DTOs.Admin;

public class CreateEmployeeDto
{
    // Allowed values: "Admin" or "LoanOfficer"
    public string Role { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string AccountStatus { get; set; } = "Active";
}
