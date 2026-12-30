using LoanVerse.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoanVerse.Data;

public static class DbInitializer
{
    public static async Task SeedInitialAdminAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        using var scope = services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var email = configuration["InitialAdmin:Email"];
        var password = configuration["InitialAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Initial Admin credentials are not configured."
            );
        }

        // Avoid creating duplicate Admin accounts.
        bool adminExists = await context.EmployeeDetails
            .AnyAsync(e => e.Email == email);

        if (adminExists)
        {
            Console.WriteLine("Initial Admin account already exists.");
            return;
        }

        var admin = new EmployeeDetails
        {
            Role = "Admin",
            FullName = "LoanVerse Administrator",
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            AccountStatus = "Active"
        };

        context.EmployeeDetails.Add(admin);

        await context.SaveChangesAsync();

        Console.WriteLine("Initial Admin account created successfully.");
    }

    public static async Task SeedInitialLoanOfficerAsync(
    IServiceProvider services,
    IConfiguration configuration)
{
    using var scope = services.CreateScope();

    var context = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    var email = configuration["InitialLoanOfficer:Email"];
    var password = configuration["InitialLoanOfficer:Password"];

    if (string.IsNullOrWhiteSpace(email) ||
        string.IsNullOrWhiteSpace(password))
    {
        throw new InvalidOperationException(
            "Initial Loan Officer credentials are not configured.");
    }

    Console.WriteLine("Checking initial Loan Officer account...");

    bool officerExists = await context.EmployeeDetails
        .AnyAsync(e => e.Email == email);

    if (officerExists)
    {
        Console.WriteLine(
            "Initial Loan Officer account already exists.");
        return;
    }

    var officer = new EmployeeDetails
    {
        Role = "LoanOfficer",
        FullName = "LoanVerse Loan Officer",
        Email = email,
        PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
        AccountStatus = "Active"
    };

    context.EmployeeDetails.Add(officer);

    await context.SaveChangesAsync();

    Console.WriteLine(
        "Initial Loan Officer account created successfully.");
}
}