
using SmartBin.DTOs.Notifications;

namespace SmartBin.Services.Notifications
{
    public interface IDeviceTokenService
    {
        Task RegisterAsync(
            int userId,
            RegisterDeviceTokenDto dto,
            CancellationToken cancellationToken = default);

        Task<bool> UnregisterAsync(
            int userId,
            UnregisterDeviceTokenDto dto,
            CancellationToken cancellationToken = default);
        
    }
}
