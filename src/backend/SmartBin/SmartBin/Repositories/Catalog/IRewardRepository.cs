using SmartBin.DTOs;
using SmartBin.Models;

namespace SmartBin.Repositories
{
    public interface IRewardRepository
    {
        Task<Reward?> GetByIdAsync(int rewardId);
        Task<List<Reward>> GetAllAsync();
        Task AddAsync(Reward reward);
        void Update(Reward reward);
        Task<(List<RewardResponseDto> Items, int TotalItems)> GetAllPagedAsync(
            int? categoryId,
            string? status,
            string? search,
            int page,
            int pageSize,
            string? sortBy,
            string? sortDir,
            CancellationToken cancellationToken = default);
        Task<int> GetRedemptionsCountAsync(int rewardId, CancellationToken cancellationToken = default);
        Task<bool> DecrementStockIfAvailableAsync(int rewardId, int quantity, CancellationToken cancellationToken = default);
        Task<int?> GetStockQuantityAsync(int rewardId, CancellationToken cancellationToken = default);
        Task<bool> HasActiveRewardsInCategoryAsync(int categoryId);
        Task<List<Reward>> GetActiveCatalogRewardsAsync(int? categoryId, DateTime now, CancellationToken cancellationToken = default);
        Task<List<Reward>> GetFeaturedCatalogRewardsAsync(int maxCount, DateTime now, CancellationToken cancellationToken = default);
        Task<Reward?> GetActiveRewardWithCategoryAsync(int rewardId, DateTime now, CancellationToken cancellationToken = default);
        Task<List<CatalogOptionDto>> GetActiveCategoryOptionsAsync(int categoryId, DateTime now, CancellationToken cancellationToken = default);
    }
}