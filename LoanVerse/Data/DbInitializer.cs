using LoanVerse.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoanVerse.Data;

public static class DbInitializer
{
    public static async Task ApplyMigrationsAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Console.WriteLine("Applying pending EF Core database migrations...");
        await context.Database.MigrateAsync();
        Console.WriteLine("Database migrations applied successfully.");
    }

    public static async Task SeedInitialAdminAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        using var scope = services.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var email = configuration["InitialAdmin:Email"]?.Trim();
        var password = configuration["InitialAdmin:Password"];
        var normalizedEmail = email?.ToLowerInvariant();

        // Avoid creating duplicate Admin accounts and allow restarts without seed env vars
        // once an Admin account already exists in the database.
        bool adminExists = !string.IsNullOrWhiteSpace(normalizedEmail)
            ? await context.EmployeeDetails.AnyAsync(e => e.Role == "Admin" || e.Email.ToLower() == normalizedEmail)
            : await context.EmployeeDetails.AnyAsync(e => e.Role == "Admin");

        if (adminExists)
        {
            Console.WriteLine("Initial Admin account already exists.");
            return;
        }

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Initial Admin credentials are not configured."
            );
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

        var email = configuration["InitialLoanOfficer:Email"]?.Trim();
        var password = configuration["InitialLoanOfficer:Password"];
        var normalizedEmail = email?.ToLowerInvariant();

        Console.WriteLine("Checking initial Loan Officer account...");

        bool officerExists = !string.IsNullOrWhiteSpace(normalizedEmail)
            ? await context.EmployeeDetails.AnyAsync(e => e.Role == "LoanOfficer" || e.Email.ToLower() == normalizedEmail)
            : await context.EmployeeDetails.AnyAsync(e => e.Role == "LoanOfficer");

        if (officerExists)
        {
            Console.WriteLine(
                "Initial Loan Officer account already exists.");
            return;
        }

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Initial Loan Officer credentials are not configured.");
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