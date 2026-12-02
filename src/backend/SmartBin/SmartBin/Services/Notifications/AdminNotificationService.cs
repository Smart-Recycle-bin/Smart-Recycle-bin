using SmartBin.Common;
using SmartBin.Dtos.Common;
using SmartBin.DTOs.Notifications;
using SmartBin.Models;
using SmartBin.Models.Constants;
using SmartBin.Repositories;
using SmartBin.Repositories.Notifications;

namespace SmartBin.Services.Notifications
{
    public class AdminNotificationService : IAdminNotificationService
    {
        private const int MaxTitleLength = 200;
        private const int MaxMessageLength = 1000;
        private const int MaxResourceTypeLength = 80;
        private const int MaxResourceRefLength = 100;

        private readonly INotificationRepository _notificationRepository;
        private readonly IUnitOfWork _unitOfWork;

        public AdminNotificationService(
            INotificationRepository notificationRepository,
            IUnitOfWork unitOfWork)
        {
            _notificationRepository = notificationRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task PublishToAdminsAsync(
            string title,
            string? message,
            string type,
            string sourceType,
            string? sourceReferenceId,
            CancellationToken cancellationToken = default)
        {
            var adminIds = await _notificationRepository.GetActiveAdminIdsAsync(cancellationToken);
            if (adminIds.Count == 0)
            {
                return;
            }

            var now = DateTime.UtcNow;
            var notification = new Notification
            {
                Title = TruncateRequired(title, MaxTitleLength, nameof(title)),
                Message = TruncateOptional(message, MaxMessageLength),
                Type = NormalizeType(type),
                TargetType = AdminNotificationAudiences.SysAdminBroadcast,
                ResourceType = TruncateRequired(sourceType, MaxResourceTypeLength, nameof(sourceType)).ToUpperInvariant(),
                ResourceId = TruncateOptional(sourceReferenceId, MaxResourceRefLength),
                CreatedAt = now,
                Recipients = adminIds.Select(adminId => new NotificationRecipient
                {
                    UserId = adminId,
                    IsRead = false
                }).ToList()
            };

            await _notificationRepository.AddAsync(notification, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        public async Task PublishToAdminAsync(
            int targetAdminId,
            string title,
            string? message,
            string type,
            string sourceType,
            string? sourceReferenceId,
            CancellationToken cancellationToken = default)
        {
            if (targetAdminId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(targetAdminId), "Target admin ID must be positive.");
            }

            var notification = new Notification
            {
                Title = TruncateRequired(title, MaxTitleLength, nameof(title)),
                Message = TruncateOptional(message, MaxMessageLength),
                Type = NormalizeType(type),
                TargetType = AdminNotificationAudiences.DirectAdmin,
                ResourceType = TruncateRequired(sourceType, MaxResourceTypeLength, nameof(sourceType)).ToUpperInvariant(),
                ResourceId = TruncateOptional(sourceReferenceId, MaxResourceRefLength),
                CreatedAt = DateTime.UtcNow,
                Recipients = new List<NotificationRecipient>
                {
                    new()
                    {
                        UserId = targetAdminId,
                        IsRead = false
                    }
                }
            };

            await _notificationRepository.AddAsync(notification, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        public async Task<(AdminNotificationsFeedDto Feed, PaginationMetaDto Meta)> GetNotificationsForAdminAsync(
            int currentAdminId,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            if (page < 1)
            {
                throw new ApiException(
                    StatusCodes.Status400BadRequest,
                    "VALIDATION_ERROR",
                    "Invalid pagination values.",
                    new[] { new { field = "page", message = "page must be greater than or equal to 1." } });
            }

            if (pageSize < 1 || pageSize > 100)
            {
                throw new ApiException(
                    StatusCodes.Status400BadRequest,
                    "VALIDATION_ERROR",
                    "Invalid pagination values.",
                    new[] { new { field = "pageSize", message = "pageSize must be between 1 and 100." } });
            }

            var (items, totalItems, unreadCount) = await _notificationRepository.GetFeedForUserAsync(
                currentAdminId,
                page,
                pageSize,
                cancellationToken);

            var feed = new AdminNotificationsFeedDto
            {
                Items = items,
                UnreadCount = unreadCount
            };

            var meta = new PaginationMetaDto
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = totalItems == 0 ? 0 : (int)Math.Ceiling(totalItems / (double)pageSize)
            };

            return (feed, meta);
        }

        public async Task<MarkNotificationReadResponseDto> MarkAsReadAsync(
            int notificationId,
            int currentAdminId,
            CancellationToken cancellationToken = default)
        {
            if (notificationId <= 0)
            {
                throw new ApiException(
                    StatusCodes.Status400BadRequest,
                    "VALIDATION_ERROR",
                    "notificationId must be a positive integer.",
                    new[] { new { field = "id", message = "id must be a positive integer." } });
            }

            var updated = await _notificationRepository.MarkAsReadIfOwnedAsync(
                notificationId,
                currentAdminId,
                DateTime.UtcNow,
                cancellationToken);

            if (!updated)
            {
                throw new ApiException(
                    StatusCodes.Status404NotFound,
                    "NOT_FOUND",
                    "Notification not found.");
            }

            return new MarkNotificationReadResponseDto
            {
                Id = notificationId,
                Unread = false
            };
        }

        public async Task<MarkAllNotificationsReadResponseDto> MarkAllAsReadAsync(
            int currentAdminId,
            CancellationToken cancellationToken = default)
        {
            var remainingUnread = await _notificationRepository.MarkAllAsReadForUserAsync(
                currentAdminId,
                DateTime.UtcNow,
                cancellationToken);

            return new MarkAllNotificationsReadResponseDto
            {
                UnreadCount = remainingUnread
            };
        }

        private static string NormalizeType(string type)
        {
            var normalized = type?.Trim().ToLowerInvariant() ?? string.Empty;
            if (!AdminNotificationTypes.All.Contains(normalized))
            {
                throw new ArgumentException($"Unsupported notification type '{type}'.", nameof(type));
            }

            return normalized;
        }

        private static string TruncateRequired(string value, int maxLength, string paramName)
        {
            var trimmed = value?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                throw new ArgumentException("Value cannot be empty.", paramName);
            }

            return trimmed.Length <= maxLength ? trimmed : trimmed.Substring(0, maxLength);
        }

        private static string? TruncateOptional(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var trimmed = value.Trim();
            return trimmed.Length <= maxLength ? trimmed : trimmed.Substring(0, maxLength);
        }
    }
}
