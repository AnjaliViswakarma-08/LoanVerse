using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LoanVerse.Models;

namespace LoanVerse.Configurations;

public class EmployeeDetailsConfig
    : IEntityTypeConfiguration<EmployeeDetails>
{
    public void Configure(EntityTypeBuilder<EmployeeDetails> builder)
    {
        builder.ToTable("employee_details");

        builder.HasKey(e => e.EmployeeId);

        builder.Property(e => e.EmployeeId)
            .HasColumnName("employee_id")
            .ValueGeneratedOnAdd();

        builder.Property(e => e.Role)
            .HasColumnName("role")
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(e => e.FullName)
            .HasColumnName("full_name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(e => e.Email)
            .HasColumnName("email")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(e => e.PasswordHash)
            .HasColumnName("password_hash")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(e => e.AccountStatus)
            .HasColumnName("account_status")
            .HasMaxLength(30)
            .IsRequired();

        builder.HasIndex(e => e.Email)
            .IsUnique();
    }
}