using Microsoft.EntityFrameworkCore;
using SmartBin.Context;
using SmartBin.DTOs.Support;
using SmartBin.Models;

namespace SmartBin.Repositories.Support
{
    public class SupportTicketRepository : ISupportTicketRepository
    {
        private readonly AppDbContext _context;

        public SupportTicketRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<SupportTicket>> GetByUserIdAsync(
            int userId,
            CancellationToken cancellationToken = default)
        {
            return await _context.SupportTickets
                .AsNoTracking()
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.SupportTicketId)
                .ToListAsync(cancellationToken);
        }

        public async Task<SupportTicket?> GetByTicketCodeAsync(
            string ticketCode,
            bool includeUser = false,
            CancellationToken cancellationToken = default)
        {
            IQueryable<SupportTicket> query = _context.SupportTickets;
            if (includeUser)
            {
                query = query.Include(t => t.User);
            }

            return await query.FirstOrDefaultAsync(
                t => t.TicketCode == ticketCode,
                cancellationToken);
        }

        public async Task<(List<AdminSupportTicketItemDto> Items, int TotalItems)> GetPagedForAdminAsync(
            string? status,
            string? category,
            string? search,
            int page,
            int pageSize,
            string? sortBy,
            string? sortDir,
            CancellationToken cancellationToken = default)
        {
            var query = _context.SupportTickets
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(t => t.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(t => t.Category == category);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(t =>
                    t.TicketCode.Contains(term) ||
                    t.Description.Contains(term) ||
                    t.Category.Contains(term) ||
                    (t.SessionId != null && t.SessionId.Contains(term)) ||
                    (t.User != null &&
                        ((t.User.DisplayName != null && t.User.DisplayName.Contains(term)) ||
                         (t.User.Email != null && t.User.Email.Contains(term)))));
            }

            var totalItems = await query.CountAsync(cancellationToken);

            var isAsc = string.Equals(sortDir, "asc", StringComparison.OrdinalIgnoreCase);
            var normalizedSort = string.IsNullOrWhiteSpace(sortBy)
                ? "createdat"
                : sortBy.Trim().ToLowerInvariant();

            query = normalizedSort switch
            {
                "ticketid" => isAsc
                    ? query.OrderBy(t => t.TicketCode).ThenBy(t => t.SupportTicketId)
                    : query.OrderByDescending(t => t.TicketCode).ThenByDescending(t => t.SupportTicketId),
                "category" => isAsc
                    ? query.OrderBy(t => t.Category).ThenByDescending(t => t.CreatedAt)
                    : query.OrderByDescending(t => t.Category).ThenByDescending(t => t.CreatedAt),
                "status" => isAsc
                    ? query.OrderBy(t => t.Status).ThenByDescending(t => t.CreatedAt)
                    : query.OrderByDescending(t => t.Status).ThenByDescending(t => t.CreatedAt),
                _ => isAsc
                    ? query.OrderBy(t => t.CreatedAt).ThenBy(t => t.SupportTicketId)
                    : query.OrderByDescending(t => t.CreatedAt).ThenByDescending(t => t.SupportTicketId),
            };

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new AdminSupportTicketItemDto
                {
                    TicketId = t.TicketCode,
                    Category = t.Category,
                    Description = t.Description,
                    SessionId = t.SessionId,
                    Status = t.Status,
                    CreatedAt = t.CreatedAt,
                    UserId = t.UserId,
                    UserDisplayName = t.User != null ? t.User.DisplayName : null,
                    UserEmail = t.User != null ? t.User.Email : null,
                })
                .ToListAsync(cancellationToken);

            return (items, totalItems);
        }

        public async Task AddAsync(SupportTicket ticket, CancellationToken cancellationToken = default)
        {
            await _context.SupportTickets.AddAsync(ticket, cancellationToken);
        }

        public void Update(SupportTicket ticket)
        {
            _context.SupportTickets.Update(ticket);
        }
    }
}
