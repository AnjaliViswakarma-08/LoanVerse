namespace LoanVerse.DTOs.Admin;

public class UpdateEmployeeStatusDto
{
    // Allowed values: "Active" or "Inactive"
    public string AccountStatus { get; set; } = string.Empty;
}
