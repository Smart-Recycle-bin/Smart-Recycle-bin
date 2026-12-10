
using Microsoft.EntityFrameworkCore;
using SmartBin.Context;
using SmartBin.Models;

namespace SmartBin.Repositories.Notifications
{
    public class DeviceTokenRepository : IDeviceTokenRepository
    {
        private readonly AppDbContext _context;

        public DeviceTokenRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<UserDeviceToken?> GetByHashAsync(
            string deviceTokenHash,
            CancellationToken cancellationToken = default)
        {
            return await _context.UserDeviceTokens
                .FirstOrDefaultAsync(
                    d => d.DeviceTokenHash == deviceTokenHash,
                    cancellationToken);
        }

        public async Task AddAsync(
            UserDeviceToken deviceToken,
            CancellationToken cancellationToken = default)
        {
            await _context.UserDeviceTokens.AddAsync(
                deviceToken,
                cancellationToken);
        }

        public async Task<List<UserDeviceToken>> GetActiveByUserIdAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            return await _context.UserDeviceTokens
                .AsNoTracking()
                .Where(d => d.UserId == userId && d.IsActive)
                .ToListAsync(cancellationToken);
        }

        public async Task<UserDeviceToken?> GetActiveByHashAndUserIdAsync(
            string deviceTokenHash,
            int userId,
            CancellationToken cancellationToken = default)
        {
            return await _context.UserDeviceTokens
                .FirstOrDefaultAsync(
                    d => d.DeviceTokenHash == deviceTokenHash
                         && d.UserId == userId
                         && d.IsActive,
                    cancellationToken);
        }
        public async Task<List<UserDeviceToken>> GetActiveMobileTokensByUserIdAsync(
    int userId,
    CancellationToken cancellationToken = default)
        {
            return await _context.UserDeviceTokens
                .AsNoTracking()
                .Where(d =>
                    d.UserId == userId &&
                    d.IsActive &&
                    (d.DeviceType == "android" || d.DeviceType == "ios"))
                .ToListAsync(cancellationToken);
        }

        public async Task<List<UserDeviceToken>> GetActiveMobileTokensByUserIdsAsync(
            IReadOnlyCollection<int> userIds,
            CancellationToken cancellationToken = default)
        {
            if (userIds.Count == 0)
            {
                return new List<UserDeviceToken>();
            }

            return await _context.UserDeviceTokens
                .AsNoTracking()
                .Where(d =>
                    userIds.Contains(d.UserId) &&
                    d.IsActive &&
                    (d.DeviceType == "android" || d.DeviceType == "ios"))
                .ToListAsync(cancellationToken);
        }
    }
}

