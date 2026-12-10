
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBin.DTOs.Notifications;
using SmartBin.Services.Notifications;
using System.Security.Claims;

namespace SmartBin.Controllers
{
    [ApiController]
    [Route("api/v1/notifications")]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _notificationService;
        private readonly IWebHostEnvironment _environment;

        public NotificationsController(
            INotificationService notificationService,
            IWebHostEnvironment environment)
        {
            
            _notificationService = notificationService;
            _environment = environment;
        }

        private int? GetCurrentUserId()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                         ?? User.FindFirstValue("id");

            if (int.TryParse(userId, out var id))
                return id;

            return null;
        }

        // GET: api/v1/notifications?page=1&pageSize=10
        [HttpGet]
        public async Task<IActionResult> GetNotifications(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            CancellationToken cancellationToken = default)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
                return Unauthorized(new
                {
                    success = false,
                    error = new
                    {
                        code = "INVALID_USER",
                        message = "Invalid user information."
                    }
                });

            if (page < 1 || pageSize < 1 || pageSize > 100)
                return BadRequest(new
                {
                    success = false,
                    error = new
                    {
                        code = "INVALID_PAGINATION",
                        message = "Page must be positive and pageSize must be between 1 and 100."
                    }
                });

            var notifications =
                await _notificationService.GetUserNotificationsAsync(
                    userId.Value,
                    page,
                    pageSize,
                    cancellationToken);

            return Ok(new
            {
                success = true,
                data = notifications
            });
        }

        // GET: api/v1/notifications/unread-count
        [HttpGet("unread-count")]
        public async Task<IActionResult> GetUnreadCount(
            CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
                return Unauthorized();

            var count = await _notificationService.GetUnreadCountAsync(
                userId.Value,
                cancellationToken);

            return Ok(new
            {
                success = true,
                data = new
                {
                    unreadCount = count
                }
            });
        }

        // PATCH: api/v1/notifications/{notificationId}/read
        [HttpPatch("{notificationId:int}/read")]
        public async Task<IActionResult> MarkAsRead(
            int notificationId,
            CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
                return Unauthorized();

            if (notificationId <= 0)
                return BadRequest(new
                {
                    success = false,
                    error = new
                    {
                        code = "INVALID_NOTIFICATION_ID",
                        message = "Notification ID must be greater than zero."
                    }
                });

            var result = await _notificationService.MarkAsReadAsync(
                notificationId,
                userId.Value,
                cancellationToken);

            if (!result)
                return NotFound(new
                {
                    success = false,
                    error = new
                    {
                        code = "NOTIFICATION_NOT_FOUND",
                        message = "Notification was not found."
                    }
                });

            return Ok(new
            {
                success = true,
                data = new
                {
                    notificationId,
                    isRead = true
                }
            });
        }
        // POST: api/v1/notifications/mark-all-read
        [HttpPost("mark-all-read")]
        public async Task<IActionResult> MarkAllAsRead(CancellationToken cancellationToken = default)
        {
            var userId = GetCurrentUserId();

            if (userId == null)
                return Unauthorized();

            var unreadCount = await _notificationService.MarkAllAsReadAsync(
                userId.Value,
                cancellationToken);

            return Ok(new
            {
                success = true,
                data = new
                {
                    unreadCount
                }
            });
        }

        //[HttpPost("test-send")]
        //[AllowAnonymous]
        //public async Task<IActionResult> SendTestNotification(
        //    [FromBody] SendTestNotificationRequest request,
        //    CancellationToken cancellationToken)
        //{
        //    if (!_environment.IsDevelopment())
        //        return NotFound();

        //    if (request.UserId <= 0 ||
        //        string.IsNullOrWhiteSpace(request.Title) ||
        //        string.IsNullOrWhiteSpace(request.Message))
        //    {
        //        return BadRequest(new
        //        {
        //            success = false,
        //            error = new
        //            {
        //                code = "INVALID_NOTIFICATION_DATA",
        //                message = "UserId, Title and Message are required."
        //            }
        //        });
        //    }

        //    var notificationId = await _notificationService.SendToUserAsync(
        //        request.UserId,
        //        request.Title.Trim(),
        //        request.Message.Trim(),
        //        "info",
        //        cancellationToken: cancellationToken);

        //    return Ok(new
        //    {
        //        success = true,
        //        data = new { notificationId }
        //    });
        //}
    }
}

