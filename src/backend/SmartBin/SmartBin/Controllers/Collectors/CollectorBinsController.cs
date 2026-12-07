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

        /// <summary>
        /// E63-B — Details of one bin assigned to the authenticated collector
        /// </summary>
        [HttpGet("{binId:int}")]
        [ProducesResponseType(typeof(ApiResponse<CollectorBinDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetMyBinDetails(
            [FromRoute] int binId,
            CancellationToken cancellationToken = default)
        {
            if (!User.TryGetUserId(out var collectorId) || collectorId <= 0)
            {
                return UnauthorizedError();
            }

            // ApiException (400/404) is translated to the error envelope by ApiExceptionFilter.
            var details = await _binService.GetCollectorBinDetailsAsync(binId, collectorId, cancellationToken);

            return Ok(new
            {
                success = true,
                data = details
            });
        }

        /// <summary>
        /// Extended assigned bins payload (coordinates, name, district, last serviced, alerts) for Collector mobile map and fleet list
        /// </summary>
        [HttpGet("assigned")]
        [ProducesResponseType(typeof(ApiResponse<List<CollectorAssignedBinDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        public async Task<IActionResult> GetAssignedBinsDetailed(CancellationToken cancellationToken = default)
        {
            if (!User.TryGetUserId(out var collectorId) || collectorId <= 0)
            {
                return UnauthorizedError();
            }

            var bins = await _binService.GetCollectorAssignedBinsAsync(collectorId, cancellationToken);

            return Ok(new
            {
                success = true,
                data = bins
            });
        }

        /// <summary>
        /// Extended details of a single bin assigned to the authenticated collector
        /// </summary>
        [HttpGet("{binId:int}/details")]
        [ProducesResponseType(typeof(ApiResponse<CollectorAssignedBinDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetAssignedBinDetailed(
            [FromRoute] int binId,
            CancellationToken cancellationToken = default)
        {
            if (!User.TryGetUserId(out var collectorId) || collectorId <= 0)
            {
                return UnauthorizedError();
            }

            var details = await _binService.GetCollectorAssignedBinDetailsAsync(binId, collectorId, cancellationToken);

            return Ok(new
            {
                success = true,
                data = details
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
