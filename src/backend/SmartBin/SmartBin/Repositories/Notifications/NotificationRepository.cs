
using Microsoft.EntityFrameworkCore;
using SmartBin.Context;
using SmartBin.Models;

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
    }
}
