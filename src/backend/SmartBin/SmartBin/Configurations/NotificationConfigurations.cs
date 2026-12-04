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
}
