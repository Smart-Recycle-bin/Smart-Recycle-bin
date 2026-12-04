using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartBin.Common;
using SmartBin.Common.Swagger;
using SmartBin.DTOs.Common;
using SmartBin.DTOs.Support;
using SmartBin.Services.Support;

namespace SmartBin.Controllers
{
    [ApiController]
    [Route("api/v1/support")]
    public class SupportTicketsController : ControllerBase
    {
        private readonly ISupportTicketService _supportTicketService;

        public SupportTicketsController(ISupportTicketService supportTicketService)
        {
            _supportTicketService = supportTicketService;
        }

        [HttpGet("tickets")]
        [Authorize]
        [ProducesResponseType(typeof(ApiResponse<List<SupportTicketResponseDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
        [SwaggerResponseExample(StatusCodes.Status200OK, SwaggerExamples.SupportGetTicketsSuccess)]
        public async Task<IActionResult> GetMyTickets(CancellationToken cancellationToken)
        {
            if (!User.TryGetUserId(out int userId))
            {
                return Unauthorized(new
                {
                    success = false,
                    error = new { code = "UNAUTHORIZED", message = "Access token is missing or invalid." }
                });
            }

            var tickets = await _supportTicketService.GetMyTicketsAsync(userId, cancellationToken);

            return Ok(new
            {
                success = true,
                data = tickets
            });
        }

        [HttpPost("tickets")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<SupportTicketResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [SwaggerResponseExample(StatusCodes.Status200OK, SwaggerExamples.SupportSubmitTicketSuccess)]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, SwaggerExamples.SupportSubmitTicketBadRequest)]
        public async Task<IActionResult> SubmitTicket(
            [FromBody] CreateSupportTicketRequestDto request,
            CancellationToken cancellationToken)
        {
            int? userId = User.GetUserId();
            var ticket = await _supportTicketService.SubmitTicketAsync(userId, request, cancellationToken);

            return Ok(new
            {
                success = true,
                data = ticket
            });
        }
    }
}
