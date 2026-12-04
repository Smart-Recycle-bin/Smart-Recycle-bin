using Microsoft.AspNetCore.Http;
using SmartBin.Common;
using SmartBin.Dtos.Common;
using SmartBin.DTOs.Support;
using SmartBin.Models;
using SmartBin.Repositories;
using SmartBin.Repositories.Support;

namespace SmartBin.Services.Support
{
    public class SupportTicketService : ISupportTicketService
    {
        public static readonly IReadOnlySet<string> SupportedStatuses =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "open",
                "in_progress",
                "resolved",
                "closed",
            };

        private static readonly IReadOnlySet<string> AllowedSortFields =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "ticketId",
                "category",
                "status",
                "createdAt",
            };

        private readonly ISupportTicketRepository _supportTicketRepository;
        private readonly IUnitOfWork _unitOfWork;

        public SupportTicketService(
            ISupportTicketRepository supportTicketRepository,
            IUnitOfWork unitOfWork)
        {
            _supportTicketRepository = supportTicketRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<List<SupportTicketResponseDto>> GetMyTicketsAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            var tickets = await _supportTicketRepository.GetByUserIdAsync(userId, cancellationToken);
            return tickets.Select(MapToResponseDto).ToList();
        }

        public async Task<SupportTicketResponseDto> SubmitTicketAsync(
            int? userId,
            CreateSupportTicketRequestDto request,
            CancellationToken cancellationToken = default)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Description))
            {
                throw new ApiException(
                    StatusCodes.Status400BadRequest,
                    "VALIDATION_ERROR",
                    "Description is required.");
            }

            var ticketCode = $"TICK-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
            var category = string.IsNullOrWhiteSpace(request.Category)
                ? "general_inquiry"
                : request.Category.Trim();

            var ticket = new SupportTicket
            {
                TicketCode = ticketCode,
                UserId = userId,
                Category = category,
                Description = request.Description.Trim(),
                SessionId = string.IsNullOrWhiteSpace(request.SessionId) ? null : request.SessionId.Trim(),
                Status = "open",
                CreatedAt = DateTime.UtcNow,
            };

            await _supportTicketRepository.AddAsync(ticket, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return MapToResponseDto(ticket);
        }

        public async Task<(List<AdminSupportTicketItemDto> Items, PaginationMetaDto Meta)> GetAdminTicketsAsync(
            string? status,
            string? category,
            string? search,
            int page,
            int pageSize,
            string? sortBy,
            string? sortDir,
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

            string? normalizedStatus = null;
            if (!string.IsNullOrWhiteSpace(status))
            {
                normalizedStatus = status.Trim().ToLowerInvariant();
                if (!SupportedStatuses.Contains(normalizedStatus))
                {
                    throw new ApiException(
                        StatusCodes.Status400BadRequest,
                        "VALIDATION_ERROR",
                        "Invalid status value.",
                        new[] { new { field = "status", message = "Must be open, in_progress, resolved, or closed." } });
                }
            }

            string? normalizedCategory = null;
            if (!string.IsNullOrWhiteSpace(category))
            {
                normalizedCategory = category.Trim();
                if (normalizedCategory.Length > 50)
                {
                    throw new ApiException(
                        StatusCodes.Status400BadRequest,
                        "VALIDATION_ERROR",
                        "Invalid category filter.",
                        new[] { new { field = "category", message = "category cannot exceed 50 characters." } });
                }
            }

            string? normalizedSortBy = null;
            if (!string.IsNullOrWhiteSpace(sortBy))
            {
                normalizedSortBy = sortBy.Trim();
                if (!AllowedSortFields.Contains(normalizedSortBy))
                {
                    throw new ApiException(
                        StatusCodes.Status400BadRequest,
                        "VALIDATION_ERROR",
                        "Invalid sortBy value.",
                        new[] { new { field = "sortBy", message = "Must be one of: ticketId, category, status, createdAt." } });
                }
            }

            var normalizedSortDir = string.IsNullOrWhiteSpace(sortDir) ? "desc" : sortDir.Trim().ToLowerInvariant();
            if (normalizedSortDir != "asc" && normalizedSortDir != "desc")
            {
                throw new ApiException(
                    StatusCodes.Status400BadRequest,
                    "VALIDATION_ERROR",
                    "Invalid sortDir value.",
                    new[] { new { field = "sortDir", message = "Must be asc or desc." } });
            }

            var (items, totalItems) = await _supportTicketRepository.GetPagedForAdminAsync(
                normalizedStatus,
                normalizedCategory,
                search,
                page,
                pageSize,
                normalizedSortBy,
                normalizedSortDir,
                cancellationToken);

            foreach (var item in items)
            {
                item.CreatedAt = EnsureUtc(item.CreatedAt);
            }

            var meta = new PaginationMetaDto
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = totalItems == 0 ? 0 : (int)Math.Ceiling((double)totalItems / pageSize),
            };

            return (items, meta);
        }

        public async Task<AdminSupportTicketItemDto> GetAdminTicketByCodeAsync(
            string ticketCode,
            CancellationToken cancellationToken = default)
        {
            var normalizedCode = NormalizeTicketCode(ticketCode);
            var ticket = await _supportTicketRepository.GetByTicketCodeAsync(
                normalizedCode,
                includeUser: true,
                cancellationToken);

            if (ticket == null)
            {
                throw new ApiException(
                    StatusCodes.Status404NotFound,
                    "NOT_FOUND",
                    "Support ticket not found.");
            }

            return MapToAdminDto(ticket);
        }

        public async Task<AdminSupportTicketItemDto> UpdateTicketStatusAsync(
            string ticketCode,
            UpdateSupportTicketStatusRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var normalizedCode = NormalizeTicketCode(ticketCode);
            var normalizedStatus = request?.Status?.Trim().ToLowerInvariant() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(normalizedStatus) || !SupportedStatuses.Contains(normalizedStatus))
            {
                throw new ApiException(
                    StatusCodes.Status400BadRequest,
                    "VALIDATION_ERROR",
                    "Invalid status value.",
                    new[] { new { field = "status", message = "Must be open, in_progress, resolved, or closed." } });
            }

            var ticket = await _supportTicketRepository.GetByTicketCodeAsync(
                normalizedCode,
                includeUser: true,
                cancellationToken);

            if (ticket == null)
            {
                throw new ApiException(
                    StatusCodes.Status404NotFound,
                    "NOT_FOUND",
                    "Support ticket not found.");
            }

            if (!string.Equals(ticket.Status, normalizedStatus, StringComparison.Ordinal))
            {
                ticket.Status = normalizedStatus;
                _supportTicketRepository.Update(ticket);
                await _unitOfWork.SaveChangesAsync(cancellationToken);
            }

            return MapToAdminDto(ticket);
        }

        private static string NormalizeTicketCode(string ticketCode)
        {
            var normalized = ticketCode?.Trim().ToUpperInvariant() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalized))
            {
                throw new ApiException(
                    StatusCodes.Status400BadRequest,
                    "VALIDATION_ERROR",
                    "ticketCode is required.",
                    new[] { new { field = "ticketCode", message = "ticketCode is required." } });
            }

            return normalized;
        }

        private static SupportTicketResponseDto MapToResponseDto(SupportTicket ticket) => new()
        {
            TicketId = ticket.TicketCode,
            Category = ticket.Category,
            Description = ticket.Description,
            SessionId = ticket.SessionId,
            Status = ticket.Status,
            CreatedAt = EnsureUtc(ticket.CreatedAt),
        };

        private static AdminSupportTicketItemDto MapToAdminDto(SupportTicket ticket) => new()
        {
            TicketId = ticket.TicketCode,
            Category = ticket.Category,
            Description = ticket.Description,
            SessionId = ticket.SessionId,
            Status = ticket.Status,
            CreatedAt = EnsureUtc(ticket.CreatedAt),
            UserId = ticket.UserId,
            UserDisplayName = ticket.User?.DisplayName,
            UserEmail = ticket.User?.Email,
        };

        private static DateTime EnsureUtc(DateTime value) =>
            value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
    }
}
