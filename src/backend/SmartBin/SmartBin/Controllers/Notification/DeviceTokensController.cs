
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBin.DTOs.Notifications;
using SmartBin.Services.Notifications;

namespace SmartBin.Controllers
{
    [ApiController]
    [Route("api/v1/device-tokens")]
    [Authorize]
    public class DeviceTokensController : ControllerBase
    {
        private readonly IDeviceTokenService _deviceTokenService;

        public DeviceTokensController(
            IDeviceTokenService deviceTokenService)
        {
            _deviceTokenService = deviceTokenService;
        }

        private int GetCurrentUserId()
        {
            var userId =
                User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("id");

            if (!int.TryParse(userId, out var parsedUserId))
                throw new UnauthorizedAccessException(
                    "Invalid user ID in token.");

            return parsedUserId;
        }

        // POST: api/v1/device-tokens
        [HttpPost]
        public async Task<IActionResult> Register(
            [FromBody] RegisterDeviceTokenDto dto,
            CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();

            await _deviceTokenService.RegisterAsync(
                userId,
                dto,
                cancellationToken);

            return Ok(new
            {
                success = true,
                data = new
                {
                    message = "Device registered successfully."
                }
            });
        }

        // DELETE: api/v1/device-tokens
        [HttpDelete]
        public async Task<IActionResult> Unregister(
            [FromBody] UnregisterDeviceTokenDto dto,
            CancellationToken cancellationToken)
        {
            var userId = GetCurrentUserId();

            var result = await _deviceTokenService.UnregisterAsync(
                userId,
                dto,
                cancellationToken);

            if (!result)
            {
                return NotFound(new
                {
                    success = false,
                    error = new
                    {
                        code = "DEVICE_TOKEN_NOT_FOUND",
                        message = "Active device token was not found."
                    }
                });
            }

            return Ok(new
            {
                success = true,
                data = new
                {
                    message = "Device unregistered successfully."
                }
            });
        }
    }
}

