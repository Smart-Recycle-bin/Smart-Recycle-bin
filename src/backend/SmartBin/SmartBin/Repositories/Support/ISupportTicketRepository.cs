using SmartBin.DTOs.Support;
using SmartBin.Models;

namespace SmartBin.Repositories.Support
{
    public interface ISupportTicketRepository
    {
        Task<List<SupportTicket>> GetByUserIdAsync(int userId, CancellationToken cancellationToken = default);

        Task<SupportTicket?> GetByTicketCodeAsync(
            string ticketCode,
            bool includeUser = false,
            CancellationToken cancellationToken = default);

        Task<(List<AdminSupportTicketItemDto> Items, int TotalItems)> GetPagedForAdminAsync(
            string? status,
            string? category,
            string? search,
            int page,
            int pageSize,
            string? sortBy,
            string? sortDir,
            CancellationToken cancellationToken = default);

        Task AddAsync(SupportTicket ticket, CancellationToken cancellationToken = default);

        void Update(SupportTicket ticket);
    }
}
