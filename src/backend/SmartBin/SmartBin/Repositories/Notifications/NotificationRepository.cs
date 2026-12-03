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

        public async Task AddAsync(Notification notification, CancellationToken cancellationToken = default)
        {
            await _context.Notifications.AddAsync(notification, cancellationToken);
        }

        public async Task<List<int>> GetUserIdsByRoleAsync(string roleName, CancellationToken cancellationToken = default)
        {
            var roleId = await _context.Roles
                .AsNoTracking()
                .Where(r => r.Name == roleName)
                .Select(r => (int?)r.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (!roleId.HasValue)
            {
                return new List<int>();
            }

            return await (
                from u in _context.Users.AsNoTracking()
                join ur in _context.UserRoles.AsNoTracking() on u.Id equals ur.UserId
                where ur.RoleId == roleId.Value &&
                      u.AccountStatus.ToLower() == "active"
                orderby u.Id
                select u.Id)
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
