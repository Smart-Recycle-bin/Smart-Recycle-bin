
namespace SmartBin.Services.Notifications
{
    public interface IFirebasePushService
    {
        Task SendToDeviceAsync(
            string deviceToken,
            string title,
            string message,
            Dictionary<string, string>? data = null,
            CancellationToken cancellationToken = default
        );

        Task SendToDevicesAsync(
            IEnumerable<string> deviceTokens,
            string title,
            string message,
            Dictionary<string, string>? data = null,
            CancellationToken cancellationToken = default
        );
    }
}
