using System.ComponentModel.DataAnnotations;

namespace SmartBin.DTOs.RewardCategories
{
    public class RewardCategoryResponseDto
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = null!;
        public string Status { get; set; } = null!;
        public string? LogoUrl { get; set; }
    }

    public class CreateRewardCategoryRequestDto
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = null!;

        [MaxLength(500)]
        public string? LogoUrl { get; set; }
    }

    public class UpdateRewardCategoryRequestDto
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = null!;

        [MaxLength(500)]
        public string? LogoUrl { get; set; }
    }

    public class CategoryArchiveStatusDto
    {
        public int CategoryId { get; set; }
        public string Status { get; set; } = "archived";
        public DateTime? ArchivedAt { get; set; }
    }
}
