using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartBin.Models;
using SmartBin.Models.Constants;

namespace SmartBin.Configurations
{
    public class RewardCategoryConfiguration : IEntityTypeConfiguration<RewardCategory>
    {
        public void Configure(EntityTypeBuilder<RewardCategory> builder)
        {
            builder.ToTable("REWARD_CATEGORY");
            builder.HasKey(c => c.CategoryId);

            builder.HasIndex(c => c.Name)
                .IsUnique();

            builder.Property(c => c.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(c => c.LogoUrl)
                .HasMaxLength(1000);

            builder.Property(c => c.IsActive)
                .HasDefaultValue(true);
        }
    }

    public class RewardConfiguration : IEntityTypeConfiguration<Reward>
    {
        public void Configure(EntityTypeBuilder<Reward> builder)
        {
            builder.ToTable("REWARD", tb =>
            {
                tb.HasCheckConstraint("CK_REWARD_PointsCost_Positive", "[PointsCost] > 0");
                tb.HasCheckConstraint("CK_REWARD_StockQuantity_NonNegative", "[StockQuantity] >= 0");
            });
            builder.HasKey(r => r.RewardId);

            builder.Property(r => r.Name)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(r => r.Description)
                .HasMaxLength(500);

            builder.Property(r => r.ImageUrl)
                .HasMaxLength(1000);

            builder.Property(r => r.VoucherCodeType)
                .HasMaxLength(50);

            builder.Property(r => r.StockQuantity)
                .HasDefaultValue(0);

            builder.Property(r => r.IsActive)
                .HasDefaultValue(true);

            builder.HasOne(r => r.Category)
                .WithMany(c => c.Rewards)
                .HasForeignKey(r => r.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }

    public class VoucherConfiguration : IEntityTypeConfiguration<Voucher>
    {
        public void Configure(EntityTypeBuilder<Voucher> builder)
        {
            builder.ToTable("VOUCHER");
            builder.HasKey(v => v.VoucherId);

            builder.Property(v => v.Code).IsRequired().HasMaxLength(50);
            builder.Property(v => v.Status).IsRequired().HasMaxLength(20).HasDefaultValue(VoucherStatus.Unused);
            builder.Property(v => v.ValueEgpAtRedemption).HasColumnType("decimal(18, 2)");

            builder.HasIndex(v => v.Code).IsUnique();
            builder.HasIndex(v => v.RedemptionId).IsUnique();
            builder.HasIndex(v => new { v.UserId, v.RedeemedAt });

            builder.HasOne(v => v.User)
                .WithMany()
                .HasForeignKey(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(v => v.Reward)
                .WithMany()
                .HasForeignKey(v => v.RewardId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
