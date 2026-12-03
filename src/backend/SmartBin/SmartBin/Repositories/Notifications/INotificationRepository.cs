
using SmartBin.Models;

namespace SmartBin.Repositories.Notifications
{
    public interface INotificationRepository
    {
        Task AddAsync(
            Notification notification,
            CancellationToken cancellationToken = default);

        Task<List<int>> GetUserIdsByRoleAsync(
            string roleName,
            CancellationToken cancellationToken = default);

        Task<List<NotificationRecipient>> GetUserNotificationsAsync(
            int userId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default);

        Task<int> GetUnreadCountAsync(
            int userId,
            CancellationToken cancellationToken = default);

        Task<NotificationRecipient?> GetUserNotificationAsync(
            int notificationId,
            int userId,
            CancellationToken cancellationToken = default);
        Task<List<int>> GetUserIdsByRolesAsync(
    IEnumerable<string> roleNames,
    CancellationToken cancellationToken = default);
    }
}
