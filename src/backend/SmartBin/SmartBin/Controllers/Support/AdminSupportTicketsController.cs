using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBin.DTOs.Common;
using SmartBin.DTOs.Support;
using SmartBin.Services.Support;

namespace SmartBin.Controllers.Support
{
    [ApiController]
    [Route("api/v1/admin/support/tickets")]
    [Authorize(Roles = "SYS_ADMIN")]
    public class AdminSupportTicketsController : ControllerBase
    {
        private readonly ISupportTicketService _supportTicketService;

        public AdminSupportTicketsController(ISupportTicketService supportTicketService)
        {
            _supportTicketService = supportTicketService;
        }

        [HttpGet]
        [ProducesResponseType(typeof(PagedApiResponse<List<AdminSupportTicketItemDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetTickets(
            [FromQuery] string? status = null,
            [FromQuery] string? category = null,
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? sortBy = "createdAt",
            [FromQuery] string? sortDir = "desc",
            CancellationToken cancellationToken = default)
        {
            var (items, meta) = await _supportTicketService.GetAdminTicketsAsync(
                status,
                category,
                search,
                page,
                pageSize,
                sortBy,
                sortDir,
                cancellationToken);

            return Ok(new
            {
                success = true,
                data = items,
                meta
            });
        }

        [HttpGet("{ticketCode}")]
        [ProducesResponseType(typeof(ApiResponse<AdminSupportTicketItemDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetTicketDetail(
            [FromRoute] string ticketCode,
            CancellationToken cancellationToken = default)
        {
            var ticket = await _supportTicketService.GetAdminTicketByCodeAsync(ticketCode, cancellationToken);

            return Ok(new
            {
                success = true,
                data = ticket
            });
        }

        [HttpPatch("{ticketCode}/status")]
        [ProducesResponseType(typeof(ApiResponse<AdminSupportTicketItemDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateTicketStatus(
            [FromRoute] string ticketCode,
            [FromBody] UpdateSupportTicketStatusRequestDto request,
            CancellationToken cancellationToken = default)
        {
            var updated = await _supportTicketService.UpdateTicketStatusAsync(
                ticketCode,
                request,
                cancellationToken);

            return Ok(new
            {
                success = true,
                data = updated
            });
        }
    }
}
