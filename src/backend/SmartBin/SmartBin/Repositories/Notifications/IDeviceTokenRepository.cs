
using SmartBin.Models;

namespace SmartBin.Repositories.Notifications
{
    public interface IDeviceTokenRepository
    {
        Task<UserDeviceToken?> GetByHashAsync(
            string deviceTokenHash,
            CancellationToken cancellationToken = default);

        Task AddAsync(
            UserDeviceToken deviceToken,
            CancellationToken cancellationToken = default);

        Task<List<UserDeviceToken>> GetActiveByUserIdAsync(
            int userId,
            CancellationToken cancellationToken = default);

        Task<UserDeviceToken?> GetActiveByHashAndUserIdAsync(
            string deviceTokenHash,
            int userId,
            CancellationToken cancellationToken = default);
        Task<List<UserDeviceToken>> GetActiveMobileTokensByUserIdAsync(
            int userId,
            CancellationToken cancellationToken = default);

        Task<List<UserDeviceToken>> GetActiveMobileTokensByUserIdsAsync(
            IReadOnlyCollection<int> userIds,
            CancellationToken cancellationToken = default);
    }
}
