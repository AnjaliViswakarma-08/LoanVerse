using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LoanVerse.Models;

namespace LoanVerse.Configurations;

public class FeedbackConfig : IEntityTypeConfiguration<Feedback>
{
    public void Configure(EntityTypeBuilder<Feedback> builder)
    {
        builder.ToTable("feedback");

        builder.HasKey(f => f.FeedbackId);

        builder.Property(f => f.FeedbackId)
            .HasColumnName("feedback_id")
            .ValueGeneratedOnAdd();

        builder.Property(f => f.CustomerId)
            .HasColumnName("customer_id");

        builder.Property(f => f.Suggestion)
            .HasColumnName("suggestion")
            .IsRequired();

        builder.HasOne(f => f.Customer)
            .WithMany(c => c.Feedbacks)
            .HasForeignKey(f => f.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}