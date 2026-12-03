using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SmartBin.Common.Swagger;
using SmartBin.Dtos.Bins;
using SmartBin.DTOs.Common;
using SmartBin.Services;
using SmartBin.Services.Bins;

namespace SmartBin.Controllers
{
    [ApiController]
    [Route("api/v1/bins")]
    public class BinsController : ControllerBase
    {
        private readonly IBinService _binService;

        public BinsController(IBinService binService)
        {
            _binService = binService;
        }

        /// <summary>
        /// E60 — Citizen bin map
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<List<CitizenBinDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [SwaggerResponseExample(StatusCodes.Status200OK, SwaggerExamples.BinsNearbySuccess)]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, SwaggerExamples.ValidationError)]
        public async Task<IActionResult> GetNearbyBins(
            [FromQuery] double? lat,
            [FromQuery] double? lng,
            [FromQuery] double? radiusKm = 1.0)
        {
            try
            {
                var bins = await _binService.GetNearbyBinsAsync(lat, lng, radiusKm);
                return Ok(new
                {
                    success = true,
                    data = bins
                });
            }
            catch (ApiException ex)
            {
                return StatusCode(ex.StatusCode, new
                {
                    success = false,
                    error = new
                    {
                        code = ex.ErrorCode,
                        message = ex.Message,
                        details = ex.Details
                    }
                });
            }
        }

        /// <summary>
        /// E64 — Search bins and locations
        /// </summary>
        [HttpGet("search")]
        [ProducesResponseType(typeof(ApiResponse<List<SearchBinDto>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [SwaggerResponseExample(StatusCodes.Status200OK, SwaggerExamples.BinsSearchSuccess)]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, SwaggerExamples.ValidationError)]
        public async Task<IActionResult> SearchBins(
            [FromQuery] string query,
            [FromQuery] double? lat,
            [FromQuery] double? lng,
            [FromQuery] int limit = 20)
        {
            try
            {
                var results = await _binService.SearchBinsAsync(query, lat, lng, limit);
                return Ok(new
                {
                    success = true,
                    data = results
                });
            }
            catch (ApiException ex)
            {
                return StatusCode(ex.StatusCode, new
                {
                    success = false,
                    error = new
                    {
                        code = ex.ErrorCode,
                        message = ex.Message,
                        details = ex.Details
                    }
                });
            }
        }

        /// <summary>
        /// E61 — Bin details
        /// </summary>
        [HttpGet("{binId}")]
        [ProducesResponseType(typeof(ApiResponse<BinDetailsDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
        [SwaggerResponseExample(StatusCodes.Status200OK, SwaggerExamples.BinDetailsSuccess)]
        [SwaggerResponseExample(StatusCodes.Status400BadRequest, SwaggerExamples.ValidationError)]
        [SwaggerResponseExample(StatusCodes.Status404NotFound, SwaggerExamples.NotFound)]
        public async Task<IActionResult> GetBinDetails([FromRoute] string binId)
        {
            var cleanId = binId.Replace("bin-", "", StringComparison.OrdinalIgnoreCase).Replace("bin_", "", StringComparison.OrdinalIgnoreCase);
            if (!int.TryParse(cleanId, out int numericBinId))
            {
                return BadRequest(new
                {
                    success = false,
                    error = new
                    {
                        code = "VALIDATION_ERROR",
                        message = "Invalid bin ID format."
                    }
                });
            }

            try
            {
                var role = User.FindFirst("role")?.Value ?? "USER_CITIZEN";
                var details = await _binService.GetBinDetailsAsync(numericBinId, role);
                return Ok(new
                {
                    success = true,
                    data = details
                });
            }
            catch (ApiException ex)
            {
                return StatusCode(ex.StatusCode, new
                {
                    success = false,
                    error = new
                    {
                        code = ex.ErrorCode,
                        message = ex.Message,
                        details = ex.Details
                    }
                });
            }
        }

        /// <summary>
        /// E62 — Mark an assigned bin as serviced (OPS_COLLECTOR, assigned collector only)
        /// </summary>
        [HttpPost("{binId:int}/service")]
        [Authorize(Roles = "OPS_COLLECTOR")]
        [ProducesResponseType(typeof(ApiResponse<ServiceBinResponseDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
        public async Task<IActionResult> ServiceBin(
            [FromRoute] int binId,
            CancellationToken cancellationToken = default)
        {
            // Collector identity comes from the JWT only — never from the request.
            if (!User.TryGetUserId(out var collectorId) || collectorId <= 0)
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

            // ApiException (400/403/404) is translated to the error envelope by ApiExceptionFilter.
            var result = await _binService.ServiceBinAsync(binId, collectorId, cancellationToken);

            return Ok(new
            {
                success = true,
                data = result
            });
        }
    }
}
