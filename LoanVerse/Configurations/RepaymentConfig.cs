using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LoanVerse.Models;

namespace LoanVerse.Configurations;

public class RepaymentConfig : IEntityTypeConfiguration<Repayment>
{
    public void Configure(EntityTypeBuilder<Repayment> builder)
    {
        builder.ToTable("repayment");

        builder.HasKey(r => r.RepaymentId);

        builder.Property(r => r.RepaymentId)
            .HasColumnName("repayment_id")
            .ValueGeneratedOnAdd();

        builder.Property(r => r.ApplicationId)
            .HasColumnName("application_id");

        builder.Property(r => r.OutstandingAmount)
            .HasColumnName("outstanding_amount")
            .HasPrecision(18, 2);

        builder.Property(r => r.RepaymentDate)
            .HasColumnName("repayment_date");

        builder.Property(r => r.RepaymentAmount)
            .HasColumnName("repayment_amount")
            .HasPrecision(18, 2);

        builder.HasOne(r => r.LoanApplication)
            .WithMany(a => a.Repayments)
            .HasForeignKey(r => r.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => r.ApplicationId);
    }
}