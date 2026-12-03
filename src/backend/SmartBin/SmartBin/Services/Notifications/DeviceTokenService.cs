
using System.Security.Cryptography;
using System.Text;
using SmartBin.DTOs.Notifications;
using SmartBin.Models;
using SmartBin.Repositories.Abstractions;
using SmartBin.Repositories.Notifications;

namespace SmartBin.Services.Notifications
{
    public class DeviceTokenService : IDeviceTokenService
    {
        private readonly IDeviceTokenRepository _deviceTokenRepository;
        private readonly IUnitOfWork _unitOfWork;

        public DeviceTokenService(
            IDeviceTokenRepository deviceTokenRepository,
            IUnitOfWork unitOfWork)
        {
            _deviceTokenRepository = deviceTokenRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task RegisterAsync(
            int userId,
            RegisterDeviceTokenDto dto,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(dto.DeviceToken))
                throw new ArgumentException("Device token is required.");

            var deviceType = dto.DeviceType.Trim().ToLowerInvariant();

            if (deviceType != "android" &&
                deviceType != "ios" &&
                deviceType != "web")
            {
                throw new ArgumentException(
                    "Device type must be android, ios, or web.");
            }

            var token = dto.DeviceToken.Trim();
            var tokenHash = GenerateTokenHash(token);

            var existingToken = await _deviceTokenRepository.GetByHashAsync(
                tokenHash,
                cancellationToken);

            if (existingToken is not null)
            {
                // The same device may sign in using another account.
                existingToken.UserId = userId;
                existingToken.DeviceToken = token;
                existingToken.DeviceType = deviceType;
                existingToken.IsActive = true;
                existingToken.LastUsedAt = DateTime.UtcNow;
            }
            else
            {
                var deviceToken = new UserDeviceToken
                {
                    UserId = userId,
                    DeviceToken = token,
                    DeviceTokenHash = tokenHash,
                    DeviceType = deviceType,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    LastUsedAt = DateTime.UtcNow
                };

                await _deviceTokenRepository.AddAsync(
                    deviceToken,
                    cancellationToken);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> UnregisterAsync(
            int userId,
            UnregisterDeviceTokenDto dto,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(dto.DeviceToken))
                throw new ArgumentException("Device token is required.");

            var tokenHash = GenerateTokenHash(dto.DeviceToken.Trim());

            var deviceToken =
                await _deviceTokenRepository.GetActiveByHashAndUserIdAsync(
                    tokenHash,
                    userId,
                    cancellationToken);

            if (deviceToken is null)
                return false;

            deviceToken.IsActive = false;

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return true;
        }

        private static string GenerateTokenHash(string token)
        {
            var tokenBytes = Encoding.UTF8.GetBytes(token);
            var hashBytes = SHA256.HashData(tokenBytes);

            return Convert.ToHexString(hashBytes);
        }


    }
}

