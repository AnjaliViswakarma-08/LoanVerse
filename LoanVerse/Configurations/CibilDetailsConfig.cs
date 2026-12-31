using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LoanVerse.Models;

namespace LoanVerse.Configurations;

public class CibilDetailsConfig
    : IEntityTypeConfiguration<CibilDetails>
{
    public void Configure(EntityTypeBuilder<CibilDetails> builder)
    {
        builder.ToTable("cibil_details");

        builder.HasKey(c => c.CibilId);

        builder.Property(c => c.CibilId)
            .HasColumnName("cibil_id")
            .ValueGeneratedOnAdd();

        builder.Property(c => c.PanNumber)
            .HasColumnName("pan_number")
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(c => c.CustomerId)
            .HasColumnName("customer_id");

        builder.Property(c => c.ApplicationId)
            .HasColumnName("application_id");

        builder.Property(c => c.AadhaarNumber)
            .HasColumnName("aadhaar_number")
            .HasMaxLength(12);

        builder.Property(c => c.KycStatus)
            .HasColumnName("kyc_status")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(c => c.FullName)
            .HasColumnName("full_name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(c => c.Income)
            .HasColumnName("income")
            .HasPrecision(18, 2);

        builder.Property(c => c.CibilScore)
            .HasColumnName("cibil_score");

        builder.Property(c => c.ExistingObligations)
            .HasColumnName("existing_obligations")
            .HasPrecision(18, 2);

        // Customer 1:M CIBIL records
        builder.HasOne(c => c.Customer)
            .WithMany(cu => cu.CibilRecords)
            .HasForeignKey(c => c.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Loan Application 1:1 CIBIL Details
        builder.HasOne(c => c.LoanApplication)
            .WithOne(a => a.CibilDetails)
            .HasForeignKey<CibilDetails>(c => c.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_cibil_score",
                "cibil_score IS NULL OR (cibil_score >= 300 AND cibil_score <= 900)"
            );
        });
    }
}