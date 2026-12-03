
using Microsoft.EntityFrameworkCore;
using SmartBin.Context;
using SmartBin.DTOs.Notifications;
using SmartBin.Models;
using SmartBin.Models.Constants;

namespace SmartBin.Repositories.Notifications
{
    public class NotificationRepository : INotificationRepository
    {
        private readonly AppDbContext _context;

        public NotificationRepository(AppDbContext context)
        {
            _context = context;
        }

        // Add a new notification
        public async Task AddAsync(
            Notification notification,
            CancellationToken cancellationToken = default)
        {
            await _context.Notifications.AddAsync(
                notification,
                cancellationToken);
        }

        // Get all users assigned to a specific role
        public async Task<List<int>> GetUserIdsByRoleAsync(
            string roleName,
            CancellationToken cancellationToken = default)
        {
            return await (
                from ur in _context.UserRoles.AsNoTracking()
                join r in _context.Roles.AsNoTracking()
                    on ur.RoleId equals r.Id
                where r.Name == roleName
                select ur.UserId
            ).ToListAsync(cancellationToken);
        }

        // Get paginated notifications for a specific user
        public async Task<List<NotificationRecipient>> GetUserNotificationsAsync(
            int userId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            return await _context.NotificationRecipients
                .AsNoTracking()
                .Include(r => r.Notification)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.Notification.CreatedAt)
                .ThenByDescending(r => r.NotificationId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);
        }

        // Get unread notifications count for a specific user
        public async Task<int> GetUnreadCountAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            return await _context.NotificationRecipients
                .CountAsync(
                    r => r.UserId == userId && !r.IsRead,
                    cancellationToken);
        }

        // Get a specific notification belonging to a specific user
        public async Task<NotificationRecipient?> GetUserNotificationAsync(
            int notificationId,
            int userId,
            CancellationToken cancellationToken = default)
        {
            return await _context.NotificationRecipients
                .Include(r => r.Notification)
                .FirstOrDefaultAsync(
                    r => r.NotificationId == notificationId &&
                         r.UserId == userId,
                    cancellationToken);
        }
        public async Task<List<int>> GetUserIdsByRolesAsync(
    IEnumerable<string> roleNames,
    CancellationToken cancellationToken = default)
        {
            var roles = roleNames.ToList();

            return await (
                from ur in _context.UserRoles.AsNoTracking()
                join r in _context.Roles.AsNoTracking()
                    on ur.RoleId equals r.Id
                where r.Name != null && roles.Contains(r.Name)
                select ur.UserId
            )
            .Distinct()
            .ToListAsync(cancellationToken);
        }

        public Task<List<int>> GetActiveAdminIdsAsync(CancellationToken cancellationToken = default)
        {
            return GetUserIdsByRoleAsync(RoleNames.Admin, cancellationToken);
        }

        public async Task<(List<AdminNotificationItemDto> Items, int TotalItems, int UnreadCount)> GetFeedForUserAsync(
            int userId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var now = DateTime.UtcNow;

            var baseQuery = _context.NotificationRecipients
                .AsNoTracking()
                .Where(r => r.UserId == userId &&
                            (r.Notification.ExpiresAt == null || r.Notification.ExpiresAt > now));

            var totalItems = await baseQuery.CountAsync(cancellationToken);
            var unreadCount = await baseQuery.CountAsync(r => !r.IsRead, cancellationToken);

            var rows = await baseQuery
                .OrderByDescending(r => r.Notification.CreatedAt)
                .ThenByDescending(r => r.NotificationId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new
                {
                    r.NotificationId,
                    r.Notification.Title,
                    r.Notification.Message,
                    r.Notification.CreatedAt,
                    r.IsRead,
                    r.Notification.Type,
                    r.Notification.ResourceType,
                    r.Notification.ResourceId
                })
                .ToListAsync(cancellationToken);

            var items = rows.Select(r => new AdminNotificationItemDto
            {
                Id = r.NotificationId,
                Title = r.Title,
                Message = string.IsNullOrWhiteSpace(r.Message) ? null : r.Message,
                Time = EnsureUtc(r.CreatedAt),
                Unread = !r.IsRead,
                Type = r.Type,
                SourceType = r.ResourceType ?? string.Empty,
                SourceReferenceId = r.ResourceId
            }).ToList();

            return (items, totalItems, unreadCount);
        }

        public async Task<bool> MarkAsReadIfOwnedAsync(
            int notificationId,
            int userId,
            DateTime readAtUtc,
            CancellationToken cancellationToken = default)
        {
            var recipient = await _context.NotificationRecipients
                .FirstOrDefaultAsync(
                    r => r.NotificationId == notificationId && r.UserId == userId,
                    cancellationToken);

            if (recipient == null)
            {
                return false;
            }

            if (!recipient.IsRead)
            {
                recipient.IsRead = true;
                recipient.ReadAt = readAtUtc;
                await _context.SaveChangesAsync(cancellationToken);
            }

            return true;
        }

        public async Task<int> MarkAllAsReadForUserAsync(
            int userId,
            DateTime readAtUtc,
            CancellationToken cancellationToken = default)
        {
            await _context.NotificationRecipients
                .Where(r => r.UserId == userId && !r.IsRead)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(r => r.IsRead, true)
                    .SetProperty(r => r.ReadAt, readAtUtc),
                    cancellationToken);

            return await _context.NotificationRecipients
                .AsNoTracking()
                .CountAsync(r => r.UserId == userId && !r.IsRead, cancellationToken);
        }

        private static DateTime EnsureUtc(DateTime value)
        {
            return value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
            };
        }
    }
}
