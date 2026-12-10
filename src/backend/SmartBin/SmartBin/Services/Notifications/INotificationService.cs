
using SmartBin.DTOs.Notifications;

namespace SmartBin.Services.Notifications
{
    public interface INotificationService
    {
        Task<int> SendToUserAsync(
            int userId,
            string title,
            string message,
            string type = "info",
            string? resourceType = null,
            string? resourceId = null,
            CancellationToken cancellationToken = default);

        Task<int> SendToUsersAsync(
            IEnumerable<int> userIds,
            string title,
            string message,
            string type = "info",
            string? resourceType = null,
            string? resourceId = null,
            CancellationToken cancellationToken = default);

        Task<int> SendToRoleAsync(
            string roleName,
            string title,
            string message,
            string type = "info",
            string? resourceType = null,
            string? resourceId = null,
            CancellationToken cancellationToken = default);

        //Task<List<NotificationRecipient>> GetUserNotificationsAsync(
        //    int userId,
        //    int page,
        //    int pageSize,
        //    CancellationToken cancellationToken = default);

        //Task<int> GetUnreadCountAsync(
        //    int userId,
        //    CancellationToken cancellationToken = default);

        //Task<NotificationRecipient?> GetUserNotificationAsync(
        //    int notificationId,
        //    int userId,
        //    CancellationToken cancellationToken = default);

        Task<List<NotificationDto>> GetUserNotificationsAsync(
            int userId,
            int page = 1,
            int pageSize = 10,
            CancellationToken cancellationToken = default);

        Task<int> GetUnreadCountAsync(
            int userId,
            CancellationToken cancellationToken = default);

        Task<bool> MarkAsReadAsync(
            int notificationId,
            int userId,
            CancellationToken cancellationToken = default);

        Task<int> MarkAllAsReadAsync(
            int userId,
            CancellationToken cancellationToken = default);

    }
}

