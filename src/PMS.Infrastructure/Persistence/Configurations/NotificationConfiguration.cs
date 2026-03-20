using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Channel).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Subject).HasMaxLength(200);
        builder.Property(x => x.MessageContent).IsRequired();
        builder.Property(x => x.FailureReason).HasMaxLength(500);
        builder.HasOne(x => x.Recipient).WithMany().HasForeignKey(x => x.RecipientEmployeeId);
        builder.HasIndex(x => x.Status); // For polling Pending notifications
        builder.HasIndex(x => new { x.Status, x.RetryCount }); // For retry queries
    }
}
