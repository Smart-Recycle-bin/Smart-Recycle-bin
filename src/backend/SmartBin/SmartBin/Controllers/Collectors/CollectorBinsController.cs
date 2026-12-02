using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SmartBin.Common;
using SmartBin.Dtos.Bins;
using SmartBin.DTOs.Common;
using SmartBin.Services.Bins;

namespace SmartBin.Controllers.Collectors
{
    /// <summary>
    /// Collector-facing bin endpoints. The collector is always the authenticated caller (JWT),
    /// never a value supplied in the route, query string or body.
    /// </summary>
    [ApiController]
    [Route("api/v1/collector/bins")]
    [Authorize(Roles = "OPS_COLLECTOR")]
    public class CollectorBinsController : ControllerBase
    {
        private readonly IBinService _binService;

        public CollectorBinsController(IBinService binService)
        {
            _binService = binService;
        }

        /// <summary>
        /// E63-A — Bins assigned to the authenticated collector
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<List<CollectorBinDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GetMyBins(CancellationToken cancellationToken = default)
        {
            if (!User.TryGetUserId(out var collectorId) || collectorId <= 0)
            {
                return UnauthorizedError();
            }

            var bins = await _binService.GetCollectorBinsAsync(collectorId, cancellationToken);

            return Ok(new
            {
                success = true,
                data = bins
            });
        }

        private UnauthorizedObjectResult UnauthorizedError()
        {
            return Unauthorized(new
            {
                success = false,
                error = new
                {
                    code = "UNAUTHORIZED",
                    message = "Access token is missing or invalid."
                }
            });
        }
    }
}
