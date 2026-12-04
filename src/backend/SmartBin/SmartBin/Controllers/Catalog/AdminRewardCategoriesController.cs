using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBin.DTOs.Common;
using SmartBin.DTOs.RewardCategories;
using SmartBin.Services;

namespace SmartBin.Controllers
{
    [ApiController]
    [Route("api/v1/admin/catalog/categories")]
    [Authorize(Roles = "SYS_ADMIN")]
    public class AdminRewardCategoriesController : ControllerBase
    {
        private readonly IRewardCategoryService _categoryService;

        public AdminRewardCategoriesController(IRewardCategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        // E36: Get reward categories (active by default; includeArchived=true for admin management)
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<List<RewardCategoryResponseDto>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCategories([FromQuery] bool includeArchived = false)
        {
            var categories = await _categoryService.GetCategoriesAsync(includeArchived);

            return Ok(new
            {
                success = true,
                data = categories
            });
        }

        // E37: Create reward category
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponse<RewardCategoryResponseDto>), StatusCodes.Status201Created)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> CreateCategory(
            [FromBody] CreateRewardCategoryRequestDto request)
        {
            try
            {
                var category = await _categoryService.CreateAsync(request);

                return StatusCode(201, new
                {
                    success = true,
                    data = category
                });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new
                {
                    success = false,
                    error = new
                    {
                        code = "CONFLICT",
                        message = ex.Message
                    }
                });
            }
            catch (ArgumentException ex)
            {
                return Conflict(new
                {
                    success = false,
                    error = new
                    {
                        code = "CONFLICT",
                        message = ex.Message
                    }
                });
            }
        }

        // NEW-CAT-UPDATE: Update reward category
        [HttpPut("{categoryId:int}")]
        [ProducesResponseType(typeof(ApiResponse<RewardCategoryResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> UpdateCategory(
            int categoryId,
            [FromBody] UpdateRewardCategoryRequestDto request)
        {
            var (result, category) = await _categoryService.UpdateAsync(categoryId, request);

            if (result == UpdateCategoryResult.NotFound)
            {
                return NotFound(new
                {
                    success = false,
                    error = new
                    {
                        code = "NOT_FOUND",
                        message = "Category not found."
                    }
                });
            }

            if (result == UpdateCategoryResult.ConflictNameArchived)
            {
                return Conflict(new
                {
                    success = false,
                    error = new
                    {
                        code = "CONFLICT",
                        message = "A category with this name already exists in the archive. You can unarchive it instead of renaming."
                    }
                });
            }

            if (result == UpdateCategoryResult.ConflictName)
            {
                return Conflict(new
                {
                    success = false,
                    error = new
                    {
                        code = "CONFLICT",
                        message = "A category with this name already exists."
                    }
                });
            }

            return Ok(new
            {
                success = true,
                data = category
            });
        }

        // NEW-CAT-ARCHIVE: Archive reward category
        [HttpPost("{categoryId:int}/archive")]
        [ProducesResponseType(typeof(ApiResponse<CategoryArchiveStatusDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> ArchiveCategory(int categoryId)
        {
            var result = await _categoryService.ArchiveAsync(categoryId);

            if (result == ArchiveCategoryResult.NotFound)
            {
                return NotFound(new
                {
                    success = false,
                    error = new
                    {
                        code = "NOT_FOUND",
                        message = "Category not found."
                    }
                });
            }

            if (result == ArchiveCategoryResult.AlreadyArchived)
            {
                return Conflict(new
                {
                    success = false,
                    error = new
                    {
                        code = "CONFLICT",
                        message = "Category is already archived."
                    }
                });
            }

            if (result == ArchiveCategoryResult.HasActiveRewards)
            {
                return Conflict(new
                {
                    success = false,
                    error = new
                    {
                        code = "CONFLICT",
                        message = "Cannot archive category because it has active rewards. Archive or deactivate related rewards first."
                    }
                });
            }

            return Ok(new
            {
                success = true,
                data = new CategoryArchiveStatusDto
                {
                    CategoryId = categoryId,
                    Status = "archived",
                    ArchivedAt = DateTime.UtcNow
                }
            });
        }

        // Unarchive reward category
        [HttpPost("{categoryId:int}/unarchive")]
        [ProducesResponseType(typeof(ApiResponse<CategoryArchiveStatusDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
        public async Task<IActionResult> UnarchiveCategory(int categoryId)
        {
            var result = await _categoryService.UnarchiveAsync(categoryId);

            if (result == UnarchiveCategoryResult.NotFound)
            {
                return NotFound(new
                {
                    success = false,
                    error = new
                    {
                        code = "NOT_FOUND",
                        message = "Category not found."
                    }
                });
            }

            if (result == UnarchiveCategoryResult.NotArchived)
            {
                return Conflict(new
                {
                    success = false,
                    error = new
                    {
                        code = "CONFLICT",
                        message = "Category is not archived."
                    }
                });
            }

            return Ok(new
            {
                success = true,
                data = new CategoryArchiveStatusDto
                {
                    CategoryId = categoryId,
                    Status = "active"
                }
            });
        }
    }
}
