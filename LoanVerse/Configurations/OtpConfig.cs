using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LoanVerse.Models;

namespace LoanVerse.Configurations;

public class OtpConfig : IEntityTypeConfiguration<Otp>
{
    public void Configure(EntityTypeBuilder<Otp> builder)
    {
        builder.ToTable("otp");

        builder.HasKey(o => o.OtpId);

        builder.Property(o => o.OtpId)
            .HasColumnName("otp_id")
            .ValueGeneratedOnAdd();

        builder.Property(o => o.UserId)
            .HasColumnName("user_id");

        builder.Property(o => o.OtpCode)
            .HasColumnName("otp_code")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(o => o.GeneratedAt)
            .HasColumnName("generated_at")
            .IsRequired();

        builder.Property(o => o.LockedUntil)
            .HasColumnName("locked_until");

        builder.Property(o => o.FailedAttempts)
            .HasColumnName("failed_attempts")
            .HasDefaultValue(0);

        builder.HasOne(o => o.User)
            .WithMany(u => u.Otps)
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(o => o.UserId);
    }
}