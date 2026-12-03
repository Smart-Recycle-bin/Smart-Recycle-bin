
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartBin.Models
{
    [Table("USER_DEVICE_TOKEN")]
    public class UserDeviceToken
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }

        [Required]
        [MaxLength(2000)]
        public string DeviceToken { get; set; } = string.Empty;

        [Required]
        [MaxLength(64)]
        public string DeviceTokenHash { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string DeviceType { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? LastUsedAt { get; set; }

        [ForeignKey(nameof(UserId))]
        public ApplicationUser User { get; set; } = null!;
    }
}

