using LoanVerse.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LoanVerse.Configurations;

public class DisbursementConfig : IEntityTypeConfiguration<Disbursement>
{
    public void Configure(EntityTypeBuilder<Disbursement> builder)
    {
        builder.ToTable("disbursement");

        builder.HasKey(d => d.DisbursementId);

        builder.Property(d => d.DisbursementId)
            .HasColumnName("disbursement_id")
            .ValueGeneratedOnAdd();

        builder.Property(d => d.ApplicationId)
            .HasColumnName("application_id")
            .IsRequired();

        builder.HasIndex(d => d.ApplicationId)
            .IsUnique();

        builder.Property(d => d.DisbursedAmount)
            .HasColumnName("disbursed_amount")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(d => d.TransactionReference)
            .HasColumnName("transaction_reference")
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(d => d.TransactionReference)
            .IsUnique();

        builder.Property(d => d.PaymentMode)
            .HasColumnName("payment_mode")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(d => d.Status)
            .HasColumnName("status")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(d => d.DisbursedAt)
            .HasColumnName("disbursed_at")
            .IsRequired();

        // Loan Application 1:1 Disbursement
        builder.HasOne(d => d.LoanApplication)
            .WithOne(a => a.Disbursement)
            .HasForeignKey<Disbursement>(d => d.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_disbursement_amount",
                "disbursed_amount > 0");
        });
    }
}
