using SmartBin.DTOs.RewardCategories;
using SmartBin.Models;
using SmartBin.Repositories;

namespace SmartBin.Services
{
    public class RewardCategoryService : IRewardCategoryService
    {
        private readonly IRewardCategoryRepository _categoryRepository;
        private readonly IRewardRepository _rewardRepository;
        private readonly IUnitOfWork _unitOfWork;

        public RewardCategoryService(
            IRewardCategoryRepository categoryRepository,
            IRewardRepository rewardRepository,
            IUnitOfWork unitOfWork)
        {
            _categoryRepository = categoryRepository;
            _rewardRepository = rewardRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<List<RewardCategoryResponseDto>> GetCategoriesAsync(bool includeArchived = false)
        {
            var categories = includeArchived
                ? (await _categoryRepository.GetAllAsync()).OrderBy(c => c.CategoryId).ToList()
                : await _categoryRepository.GetActiveAsync();

            return categories.Select(MapToDto).ToList();
        }

        public Task<List<RewardCategoryResponseDto>> GetActiveAsync()
        {
            return GetCategoriesAsync(includeArchived: false);
        }

        public async Task<RewardCategoryResponseDto> CreateAsync(
            CreateRewardCategoryRequestDto request)
        {
            var trimmedName = request.Name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(trimmedName))
            {
                throw new ApiException(
                    StatusCodes.Status400BadRequest,
                    "VALIDATION_ERROR",
                    "Category name is required.",
                    new[] { new { field = "name", message = "Category name is required." } });
            }

            var categories = await _categoryRepository.GetAllAsync();
            var existingCategory = categories.FirstOrDefault(c =>
                c.Name.Equals(
                    trimmedName,
                    StringComparison.OrdinalIgnoreCase));

            if (existingCategory != null)
            {
                if (!existingCategory.IsActive)
                {
                    throw new InvalidOperationException(
                        $"A category with the name '{existingCategory.Name}' already exists in the archive (ID: {existingCategory.CategoryId}). You can unarchive it using: POST /api/v1/admin/catalog/categories/{existingCategory.CategoryId}/unarchive");
                }

                throw new ArgumentException(
                    "A category with this name already exists.");
            }

            var category = new RewardCategory
            {
                Name = trimmedName,
                LogoUrl = string.IsNullOrWhiteSpace(request.LogoUrl) ? null : request.LogoUrl.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await _categoryRepository.AddAsync(category);
            await _unitOfWork.SaveChangesAsync();

            return MapToDto(category);
        }

        public async Task<(UpdateCategoryResult Result, RewardCategoryResponseDto? Category)> UpdateAsync(
            int categoryId,
            UpdateRewardCategoryRequestDto request)
        {
            var category = await _categoryRepository.GetByIdAsync(categoryId);
            if (category == null)
            {
                return (UpdateCategoryResult.NotFound, null);
            }

            var nameTrimmed = request.Name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(nameTrimmed))
            {
                throw new ApiException(
                    StatusCodes.Status400BadRequest,
                    "VALIDATION_ERROR",
                    "Category name is required.",
                    new[] { new { field = "name", message = "Category name is required." } });
            }

            var allCategories = await _categoryRepository.GetAllAsync();
            var duplicateCategory = allCategories.FirstOrDefault(c =>
                c.CategoryId != categoryId &&
                c.Name.Equals(nameTrimmed, StringComparison.OrdinalIgnoreCase));

            if (duplicateCategory != null)
            {
                if (!duplicateCategory.IsActive)
                {
                    return (UpdateCategoryResult.ConflictNameArchived, null);
                }
                return (UpdateCategoryResult.ConflictName, null);
            }

            category.Name = nameTrimmed;
            category.LogoUrl = string.IsNullOrWhiteSpace(request.LogoUrl) ? null : request.LogoUrl.Trim();
            category.UpdatedAt = DateTime.UtcNow;

            _categoryRepository.Update(category);
            await _unitOfWork.SaveChangesAsync();

            return (UpdateCategoryResult.Success, MapToDto(category));
        }

        public async Task<ArchiveCategoryResult> ArchiveAsync(int categoryId)
        {
            var category = await _categoryRepository.GetByIdAsync(categoryId);
            if (category == null)
            {
                return ArchiveCategoryResult.NotFound;
            }

            if (!category.IsActive)
            {
                return ArchiveCategoryResult.AlreadyArchived;
            }

            // Acceptance criteria: prevent archive if any active reward is associated with this category
            bool hasActiveRewards = await _rewardRepository.HasActiveRewardsInCategoryAsync(categoryId);
            if (hasActiveRewards)
            {
                return ArchiveCategoryResult.HasActiveRewards;
            }

            category.IsActive = false;
            category.UpdatedAt = DateTime.UtcNow;

            _categoryRepository.Update(category);
            await _unitOfWork.SaveChangesAsync();

            return ArchiveCategoryResult.Archived;
        }

        public async Task<UnarchiveCategoryResult> UnarchiveAsync(int categoryId)
        {
            var category = await _categoryRepository.GetByIdAsync(categoryId);
            if (category == null)
            {
                return UnarchiveCategoryResult.NotFound;
            }

            if (category.IsActive)
            {
                return UnarchiveCategoryResult.NotArchived;
            }

            category.IsActive = true;
            category.UpdatedAt = DateTime.UtcNow;

            _categoryRepository.Update(category);
            await _unitOfWork.SaveChangesAsync();

            return UnarchiveCategoryResult.Success;
        }

        private static RewardCategoryResponseDto MapToDto(RewardCategory category) => new()
        {
            CategoryId = category.CategoryId,
            Name = category.Name,
            Status = category.IsActive ? "active" : "archived",
            LogoUrl = category.LogoUrl
        };
    }
}
