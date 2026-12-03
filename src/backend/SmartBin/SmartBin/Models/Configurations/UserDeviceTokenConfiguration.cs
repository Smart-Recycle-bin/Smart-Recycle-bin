
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartBin.Models;

namespace SmartBin.Configurations
{
    public class UserDeviceTokenConfiguration
        : IEntityTypeConfiguration<UserDeviceToken>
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
