
using Microsoft.EntityFrameworkCore;
using SmartBin.DTOs.Notifications;
using SmartBin.Models;
using SmartBin.Repositories.Abstractions;
using SmartBin.Repositories.Notifications;

namespace SmartBin.Services.Notifications
{
    public class NotificationService : INotificationService
    {
        private readonly INotificationRepository _notificationRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IDeviceTokenRepository _deviceTokenRepository;
        private readonly IFirebasePushService _firebasePushService;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(
     INotificationRepository notificationRepository,
     IDeviceTokenRepository deviceTokenRepository,
     IUnitOfWork unitOfWork,
     IFirebasePushService firebasePushService,
     ILogger<NotificationService> logger)
        {
            _notificationRepository = notificationRepository;
            _deviceTokenRepository = deviceTokenRepository;
            _unitOfWork = unitOfWork;
            _firebasePushService = firebasePushService;
            _logger = logger;
        }
        public async Task<int> SendToUserAsync(
            int userId,
            string title,
            string message,
            string type = "info",
            string? resourceType = null,
            string? resourceId = null,
            CancellationToken cancellationToken = default)
        {
            return await SendToUsersAsync(
                new[] { userId },
                title,
                message,
                type,
                resourceType,
                resourceId,
                cancellationToken);
        }

        public async Task<int> SendToUsersAsync(
      IEnumerable<int> userIds,
      string title,
      string message,
      string type = "info",
      string? resourceType = null,
      string? resourceId = null,
      CancellationToken cancellationToken = default)
        {
            var recipientIds = userIds
                .Distinct()
                .ToList();

            if (recipientIds.Count == 0)
                return 0;

            // 1. Create notification
            var notification = new Notification
            {
                Title = title,
                Message = message,
                Type = type,
                TargetType = "USER",
                ResourceType = resourceType,
                ResourceId = resourceId,
                CreatedAt = DateTime.UtcNow,

                Recipients = recipientIds.Select(userId =>
                    new NotificationRecipient
                    {
                        UserId = userId,
                        IsRead = false
                    }).ToList()
            };

            // 2. Save notification first
            await _notificationRepository.AddAsync(
                notification,
                cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // 3. Find users allowed to receive push notifications
            try
            {
                var eligibleUserIds =
                    await _notificationRepository.GetUserIdsByRolesAsync(
                        new[] { "USER_CITIZEN", "OPS_COLLECTOR" },
                        cancellationToken);

                var pushRecipientIds = recipientIds
                    .Intersect(eligibleUserIds)
                    .ToList();

                // 4. Get mobile tokens only
                var deviceTokens = new List<string>();

                foreach (var userId in pushRecipientIds)
                {
                    var userTokens =
                        await _deviceTokenRepository.GetActiveMobileTokensByUserIdAsync(
                            userId,
                            cancellationToken);

                    deviceTokens.AddRange(
                        userTokens.Select(t => t.DeviceToken));
                }

                // 5. Send push notifications
                if (deviceTokens.Count > 0)
                {
                    var data = new Dictionary<string, string>
                    {
                        ["notificationId"] = notification.NotificationId.ToString()
                    };

                    if (!string.IsNullOrWhiteSpace(resourceType))
                        data["resourceType"] = resourceType;

                    if (!string.IsNullOrWhiteSpace(resourceId))
                        data["resourceId"] = resourceId;

                    await _firebasePushService.SendToDevicesAsync(
                        deviceTokens,
                        title,
                        message,
                        data,
                        cancellationToken);
                }
            }
            catch (Exception ex)
            {
                // Push failure must not undo the saved notification.
                _logger.LogError(
                    ex,
                    "Failed to send push notification {NotificationId}.",
                    notification.NotificationId);
            }

            return notification.NotificationId;
        }

        public async Task<int> SendToRoleAsync(
            string roleName,
            string title,
            string message,
            string type = "info",
            string? resourceType = null,
            string? resourceId = null,
            CancellationToken cancellationToken = default)
        {
            var userIds = await _notificationRepository.GetUserIdsByRoleAsync(
                roleName,
                cancellationToken);

            if (userIds.Count == 0)
                return 0;

            return await SendToUsersAsync(
                userIds,
                title,
                message,
                type,
                resourceType,
                resourceId,
                cancellationToken);
        }


        //public async Task<List<NotificationRecipient>> GetUserNotificationsAsync(
        //    int userId,
        //    int page,
        //    int pageSize,
        //    CancellationToken cancellationToken = default)
        //{
        //    return await _context.NotificationRecipients
        //        .AsNoTracking()
        //        .Include(r => r.Notification)
        //        .Where(r => r.UserId == userId)
        //        .OrderByDescending(r => r.Notification.CreatedAt)
        //        .Skip((page - 1) * pageSize)
        //        .Take(pageSize)
        //        .ToListAsync(cancellationToken);
        //}

        //public async Task<int> GetUnreadCountAsync(
        //    int userId,
        //    CancellationToken cancellationToken = default)
        //{
        //    return await _context.NotificationRecipients
        //        .CountAsync(
        //            r => r.UserId == userId && !r.IsRead,
        //            cancellationToken);
        //}

        //public async Task<NotificationRecipient?> GetUserNotificationAsync(
        //    int notificationId,
        //    int userId,
        //    CancellationToken cancellationToken = default)
        //{
        //    return await _context.NotificationRecipients
        //        .Include(r => r.Notification)
        //        .FirstOrDefaultAsync(
        //            r => r.NotificationId == notificationId &&
        //                 r.UserId == userId,
        //            cancellationToken);
        //}


        public async Task<List<NotificationDto>> GetUserNotificationsAsync(
            int userId,
            int page = 1,
            int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            if (page < 1)
                throw new ArgumentException("Page must be greater than zero.");

            if (pageSize < 1 || pageSize > 100)
                throw new ArgumentException("Page size must be between 1 and 100.");

            var recipients = await _notificationRepository.GetUserNotificationsAsync(
                userId,
                page,
                pageSize,
                cancellationToken);

            return recipients.Select(r => new NotificationDto
            {
                NotificationId = r.NotificationId,
                Title = r.Notification.Title,
                Message = r.Notification.Message,
                Type = r.Notification.Type,
                ResourceType = r.Notification.ResourceType,
                ResourceId = r.Notification.ResourceId,
                CreatedAt = r.Notification.CreatedAt,
                ExpiresAt = r.Notification.ExpiresAt,
                IsRead = r.IsRead,
                ReadAt = r.ReadAt
            }).ToList();
        }

        public async Task<int> GetUnreadCountAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            return await _notificationRepository.GetUnreadCountAsync(
                userId,
                cancellationToken);
        }

        public async Task<bool> MarkAsReadAsync(
            int notificationId,
            int userId,
            CancellationToken cancellationToken = default)
        {
            var recipient = await _notificationRepository.GetUserNotificationAsync(
                notificationId,
                userId,
                cancellationToken);

            if (recipient == null)
                return false;

            if (recipient.IsRead)
                return true;

            recipient.IsRead = true;
            recipient.ReadAt = DateTime.UtcNow;

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<int> MarkAllAsReadAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            return await _notificationRepository.MarkAllAsReadForUserAsync(
                userId,
                DateTime.UtcNow,
                cancellationToken);
        }


    }
}
