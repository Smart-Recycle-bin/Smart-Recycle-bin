using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartBin.Models;

namespace SmartBin.Configurations
{
    public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
    {
        public void Configure(EntityTypeBuilder<ApplicationUser> builder)
        {
            builder.Property(u => u.DisplayName).HasMaxLength(150);
            builder.Property(u => u.ProfilePhoto).HasMaxLength(1000);
            builder.Property(u => u.AccountStatus).IsRequired().HasMaxLength(30).HasDefaultValue("active");
            builder.Property(u => u.District).HasMaxLength(150);
            builder.Property(u => u.SuspensionReason).HasMaxLength(500);
            builder.Property(u => u.UnsuspensionReason).HasMaxLength(500);
            builder.HasIndex(u => u.District);
        }
    }

    public class IdentityUserRoleConfiguration : IEntityTypeConfiguration<IdentityUserRole<int>>
    {
        public void Configure(EntityTypeBuilder<IdentityUserRole<int>> builder)
        {
            builder.HasIndex(ur => ur.UserId)
                .IsUnique();
        }
    }

    public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
    {
        public void Configure(EntityTypeBuilder<RefreshToken> builder)
        {
            builder.ToTable("REFRESH_TOKEN");
            builder.HasKey(rt => rt.RefreshTokenId);

            builder.Property(rt => rt.TokenHash).IsRequired().HasMaxLength(128);
            builder.Property(rt => rt.FamilyId).IsRequired().HasMaxLength(64);
            builder.Property(rt => rt.CreatedByIp).IsRequired().HasMaxLength(64);
            builder.Property(rt => rt.UserAgent).IsRequired().HasMaxLength(512);

            builder.HasIndex(rt => rt.TokenHash)
                .IsUnique();

            builder.HasOne(rt => rt.User)
                .WithMany()
                .HasForeignKey(rt => rt.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(rt => rt.ReplacedByToken)
                .WithOne()
                .HasForeignKey<RefreshToken>(rt => rt.ReplacedByTokenId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class AuthOtpConfiguration : IEntityTypeConfiguration<AuthOtp>
    {
        public void Configure(EntityTypeBuilder<AuthOtp> builder)
        {
            builder.ToTable("AUTH_OTP");
            builder.HasKey(otp => otp.OtpId);

            builder.Property(otp => otp.Purpose).IsRequired().HasMaxLength(50);
            builder.Property(otp => otp.OtpHash).IsRequired().HasMaxLength(128);
            builder.Property(otp => otp.FailedAttempts).HasDefaultValue(0);

            builder.HasOne(otp => otp.User)
                .WithMany()
                .HasForeignKey(otp => otp.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(otp => new { otp.UserId, otp.Purpose, otp.CreatedAt });
            builder.HasIndex(otp => otp.ExpiresAt);
        }
    }
}
