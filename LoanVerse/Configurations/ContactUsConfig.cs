using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LoanVerse.Models;

namespace LoanVerse.Configurations;

public class ContactUsConfig : IEntityTypeConfiguration<ContactUs>
{
    public void Configure(EntityTypeBuilder<ContactUs> builder)
    {
        builder.ToTable("contact_us");

        builder.HasKey(c => c.ContactId);

        builder.Property(c => c.ContactId)
            .HasColumnName("contact_id")
            .ValueGeneratedOnAdd();

        builder.Property(c => c.ApplicationId)
            .HasColumnName("application_id");

        builder.Property(c => c.Subject)
            .HasColumnName("subject")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(c => c.Description)
            .HasColumnName("description")
            .IsRequired();

        builder.Property(c => c.Status)
            .HasColumnName("status")
            .HasMaxLength(30)
            .HasDefaultValue("Open")
            .IsRequired();

        builder.HasOne(c => c.LoanApplication)
            .WithMany(a => a.ContactRequests)
            .HasForeignKey(c => c.ApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}