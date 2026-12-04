using SmartBin.Dtos.Common;
using SmartBin.DTOs.Support;

namespace SmartBin.Services.Support
{
    public interface ISupportTicketService
    {
        Task<List<SupportTicketResponseDto>> GetMyTicketsAsync(
            int userId,
            CancellationToken cancellationToken = default);

        Task<SupportTicketResponseDto> SubmitTicketAsync(
            int? userId,
            CreateSupportTicketRequestDto request,
            CancellationToken cancellationToken = default);

        Task<(List<AdminSupportTicketItemDto> Items, PaginationMetaDto Meta)> GetAdminTicketsAsync(
            string? status,
            string? category,
            string? search,
            int page,
            int pageSize,
            string? sortBy,
            string? sortDir,
            CancellationToken cancellationToken = default);

        Task<AdminSupportTicketItemDto> GetAdminTicketByCodeAsync(
            string ticketCode,
            CancellationToken cancellationToken = default);

        Task<AdminSupportTicketItemDto> UpdateTicketStatusAsync(
            string ticketCode,
            UpdateSupportTicketStatusRequestDto request,
            CancellationToken cancellationToken = default);
    }
}
