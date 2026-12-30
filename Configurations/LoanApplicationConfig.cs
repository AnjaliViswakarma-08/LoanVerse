using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LoanVerse.Models;

namespace LoanVerse.Configurations;

public class LoanApplicationConfig
    : IEntityTypeConfiguration<LoanApplication>
{
    public void Configure(EntityTypeBuilder<LoanApplication> builder)
    {
        builder.ToTable("loan_application");

        builder.HasKey(a => a.ApplicationId);

        builder.Property(a => a.ApplicationId)
            .HasColumnName("application_id")
            .ValueGeneratedOnAdd();

        builder.Property(a => a.CustomerId)
            .HasColumnName("customer_id");

        builder.Property(a => a.ProductId)
            .HasColumnName("product_id");
            
        builder.Property(a => a.RequestedAmount)
            .HasColumnName("requested_amount")
            .HasPrecision(18, 2);

        builder.Property(a => a.TenureMonths)
            .HasColumnName("tenure_months");

        builder.Property(a => a.LoanPurpose)
            .HasColumnName("loan_purpose")
            .HasMaxLength(500);

        builder.Property(a => a.MonthlyIncome)
            .HasColumnName("monthly_income")
            .HasPrecision(18, 2);

        builder.Property(a => a.AssignedOfficerId)
            .HasColumnName("assigned_officer_id");

        builder.Property(a => a.Status)
            .HasColumnName("status")
            .HasMaxLength(40);

        builder.Property(a => a.SanctionedLoanAmount)
            .HasColumnName("sanctioned_loan_amount")
            .HasPrecision(18, 2);

        builder.Property(a => a.OutstandingAmount)
            .HasColumnName("outstanding_amount")
            .HasPrecision(18, 2);

        builder.Property(a => a.EmiAmount)
            .HasColumnName("emi_amount")
            .HasPrecision(18, 2);

        builder.Property(a => a.NextEmiDate)
            .HasColumnName("next_emi_date");

        builder.Property(a => a.DecidedAmount)
            .HasColumnName("decided_amount")
            .HasPrecision(18, 2);

        builder.Property(a => a.CustomerDecision)
            .HasColumnName("customer_decision")
            .HasMaxLength(50);

        // Customer 1:M Loan Applications
        builder.HasOne(a => a.Customer)
            .WithMany(c => c.LoanApplications)
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Loan Product 1:M Loan Applications
        builder.HasOne(a => a.LoanProduct)
            .WithMany(p => p.LoanApplications)
            .HasForeignKey(a => a.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Employee 1:M Loan Applications
        builder.HasOne(a => a.AssignedOfficer)
            .WithMany(e => e.LoanApplications)
            .HasForeignKey(a => a.AssignedOfficerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_loan_application_requested_amount",
                "requested_amount > 0"
            );

            t.HasCheckConstraint(
                "ck_loan_application_tenure",
                "tenure_months > 0"
            );
        });

        builder.HasIndex(a => a.CustomerId);
        builder.HasIndex(a => a.AssignedOfficerId);
    }
}