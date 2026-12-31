using LoanVerse.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LoanVerse.Configurations;

public class EmiScheduleConfig : IEntityTypeConfiguration<EmiSchedule>
{
    public void Configure(EntityTypeBuilder<EmiSchedule> builder)
    {
        builder.ToTable("emi_schedule");

        builder.HasKey(e => e.EmiScheduleId);

        builder.Property(e => e.EmiScheduleId)
            .HasColumnName("emi_schedule_id")
            .ValueGeneratedOnAdd();

        builder.Property(e => e.ApplicationId)
            .HasColumnName("application_id")
            .IsRequired();

        builder.Property(e => e.InstallmentNumber)
            .HasColumnName("installment_number")
            .IsRequired();

        builder.HasIndex(e => new { e.ApplicationId, e.InstallmentNumber })
            .IsUnique();

        builder.Property(e => e.DueDate)
            .HasColumnName("due_date")
            .IsRequired();

        builder.Property(e => e.EmiAmount)
            .HasColumnName("emi_amount")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(e => e.PrincipalComponent)
            .HasColumnName("principal_component")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(e => e.InterestComponent)
            .HasColumnName("interest_component")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(e => e.RemainingBalance)
            .HasColumnName("remaining_balance")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(e => e.Status)
            .HasColumnName("status")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(e => e.PaidDate)
            .HasColumnName("paid_date");

        builder.Property(e => e.RepaymentId)
            .HasColumnName("repayment_id");

        builder.HasOne(e => e.LoanApplication)
            .WithMany(a => a.EmiSchedules)
            .HasForeignKey(e => e.ApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Repayment)
            .WithMany()
            .HasForeignKey(e => e.RepaymentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_emi_schedule_values",
                "installment_number > 0 AND emi_amount > 0 AND remaining_balance >= 0");
        });
    }
}
