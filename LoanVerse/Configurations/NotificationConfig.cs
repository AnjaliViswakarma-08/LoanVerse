using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LoanVerse.Models;

namespace LoanVerse.Configurations;

public class NotificationConfig
    : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notification");

        builder.HasKey(n => n.NotificationId);

        builder.Property(n => n.NotificationId)
            .HasColumnName("notification_id")
            .ValueGeneratedOnAdd();

        builder.Property(n => n.ApplicationId)
            .HasColumnName("application_id");

        builder.Property(n => n.NotificationMessage)
            .HasColumnName("notification_message")
            .IsRequired();

        builder.Property(n => n.IsRead)
            .HasColumnName("is_read")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(n => n.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.HasOne(n => n.LoanApplication)
            .WithMany(a => a.Notifications)
            .HasForeignKey(n => n.ApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}