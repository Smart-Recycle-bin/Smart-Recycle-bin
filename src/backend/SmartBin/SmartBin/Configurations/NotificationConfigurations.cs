using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartBin.Models;

namespace SmartBin.Configurations
{
    public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.ToTable("NOTIFICATION");
            builder.HasKey(n => n.NotificationId);

            builder.Property(n => n.Title).IsRequired().HasMaxLength(200);
            builder.Property(n => n.Message).HasMaxLength(1000);
            builder.Property(n => n.Type).IsRequired().HasMaxLength(20).HasDefaultValue("info");
            builder.Property(n => n.TargetType).IsRequired().HasMaxLength(40).HasDefaultValue("ADMIN_BROADCAST");
            builder.Property(n => n.ResourceType).HasMaxLength(80);
            builder.Property(n => n.ResourceId).HasMaxLength(100);
            builder.Property(n => n.CreatedAt).IsRequired();
        }
    }

    public class NotificationRecipientConfiguration : IEntityTypeConfiguration<NotificationRecipient>
    {
        public void Configure(EntityTypeBuilder<NotificationRecipient> builder)
        {
            builder.ToTable("NOTIFICATION_RECIPIENT");

            builder.HasKey(r => new
            {
                r.NotificationId,
                r.UserId
            });

            builder.HasOne(r => r.Notification)
                .WithMany(n => n.Recipients)
                .HasForeignKey(r => r.NotificationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(r => r.User)
                .WithMany(u => u.ReceivedNotifications)
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class UserDeviceTokenConfiguration : IEntityTypeConfiguration<UserDeviceToken>
    {
        public void Configure(EntityTypeBuilder<UserDeviceToken> builder)
        {
            builder.ToTable("USER_DEVICE_TOKEN");

            builder.HasKey(d => d.Id);

            builder.Property(d => d.DeviceToken)
                .IsRequired()
                .HasMaxLength(2000);
            builder.Property(d => d.DeviceTokenHash)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(d => d.DeviceType)
                .IsRequired()
                .HasMaxLength(20);

            // Each FCM token must be registered only once.
            builder.HasIndex(d => d.DeviceTokenHash)
                .IsUnique();

            builder.HasOne(d => d.User)
                .WithMany(u => u.DeviceTokens)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
