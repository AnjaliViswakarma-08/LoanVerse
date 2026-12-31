using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LoanVerse.Models;

namespace LoanVerse.Configurations;

public class CustomerConfig : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customer");

        builder.HasKey(c => c.CustomerId);

        builder.Property(c => c.CustomerId)
            .HasColumnName("customer_id")
            .ValueGeneratedOnAdd();

        builder.Property(c => c.FullName)
            .HasColumnName("full_name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(c => c.DateOfBirth)
            .HasColumnName("date_of_birth");

        builder.Property(c => c.PanNumber)
            .HasColumnName("pan_number")
            .HasMaxLength(10)
            .IsRequired();

        builder.HasIndex(c => c.PanNumber)
            .IsUnique();

        builder.Property(c => c.RegisteredEmail)
            .HasColumnName("registered_email")
            .HasMaxLength(150);

        builder.Property(c => c.RegisteredMobile)
            .HasColumnName("registered_mobile")
            .HasMaxLength(15);

        builder.Property(c => c.ResidentialAddress)
            .HasColumnName("residential_address");

        builder.Property(c => c.CustomerSince)
            .HasColumnName("customer_since");

        builder.Property(c => c.AccountNumber)
            .HasColumnName("account_number")
            .HasMaxLength(30);

        builder.HasIndex(c => c.AccountNumber)
            .IsUnique();

        builder.Property(c => c.AvailableBalance)
            .HasColumnName("available_balance")
            .HasPrecision(18, 2);

        builder.Property(c => c.AverageBalance)
            .HasColumnName("average_balance")
            .HasPrecision(18, 2);

        builder.Property(c => c.AverageMonthlyBalance)
            .HasColumnName("average_monthly_balance")
            .HasPrecision(18, 2);

        builder.Property(c => c.ReturnedPaymentCount)
            .HasColumnName("returned_payment_count");

        builder.Property(c => c.RepaymentRate)
            .HasColumnName("repayment_rate")
            .HasPrecision(5, 2);
    }
}