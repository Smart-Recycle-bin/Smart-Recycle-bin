
using System.ComponentModel.DataAnnotations;

namespace SmartBin.DTOs.Notifications
{
    public class RegisterDeviceTokenDto
    {
        [Required]
        [MaxLength(2000)]
        public string DeviceToken { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string DeviceType { get; set; } = string.Empty;
    }
}
