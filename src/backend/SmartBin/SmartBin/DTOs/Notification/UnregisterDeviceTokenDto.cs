
using System.ComponentModel.DataAnnotations;

namespace SmartBin.DTOs.Notifications
{
    public class UnregisterDeviceTokenDto
    {
        [Required]
        [MaxLength(2000)]
        public string DeviceToken { get; set; } = string.Empty;
    }
}
