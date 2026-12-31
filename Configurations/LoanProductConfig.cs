using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LoanVerse.Models;

namespace LoanVerse.Configurations;

public class LoanProductConfig
    : IEntityTypeConfiguration<LoanProduct>
{
    public void Configure(EntityTypeBuilder<LoanProduct> builder)
    {
        builder.ToTable("loan_product");

        builder.HasKey(p => p.ProductId);

        builder.Property(p => p.ProductId)
            .HasColumnName("product_id")
            .ValueGeneratedOnAdd();

        builder.Property(p => p.ProductName)
            .HasColumnName("product_name")
            .HasMaxLength(100)
            .IsRequired();
        builder.HasIndex(p => p.ProductName)
            .IsUnique();

        builder.Property(p => p.InterestRate)
            .HasColumnName("interest_rate")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(p => p.MinimumAmount)
            .HasColumnName("minimum_amount")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(p => p.MaximumAmount)
            .HasColumnName("maximum_amount")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(p => p.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_loan_product_interest_rate",
                "interest_rate >= 0 AND interest_rate <= 100"
            );

            t.HasCheckConstraint(
                "ck_loan_product_amount",
                "minimum_amount >= 0 AND maximum_amount >= minimum_amount"
            );
        });

        builder.HasData(
            new LoanProduct
            {
                ProductId = 1,
                ProductName = "Personal Loan",
                InterestRate = 12.5m,
                MinimumAmount = 50000m,
                MaximumAmount = 1000000m,
                IsActive = true
            },
            new LoanProduct
            {
                ProductId = 2,
                ProductName = "Home Loan",
                InterestRate = 8.5m,
                MinimumAmount = 500000m,
                MaximumAmount = 50000000m,
                IsActive = true
            },
            new LoanProduct
            {
                ProductId = 3,
                ProductName = "Education Loan",
                InterestRate = 9.0m,
                MinimumAmount = 50000m,
                MaximumAmount = 20000000m,
                IsActive = true
            },
            new LoanProduct
            {
                ProductId = 4,
                ProductName = "Vehicle Loan",
                InterestRate = 10.0m,
                MinimumAmount = 100000m,
                MaximumAmount = 25000000m,
                IsActive = true
            }
        );
    }
}