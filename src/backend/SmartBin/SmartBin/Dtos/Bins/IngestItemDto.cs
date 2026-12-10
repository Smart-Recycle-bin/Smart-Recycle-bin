using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace SmartBin.Dtos.Bins
{
    public class IngestItemRequestDto
    {
        [Required(ErrorMessage = "image is required.")]
        public IFormFile Image { get; set; } = null!;

        [Required(ErrorMessage = "capturedAt is required.")]
        public DateTime CapturedAt { get; set; }
    }

    public class IngestBinItemRequestDto
    {
        public IFormFile? Image { get; set; }
        public IFormFile? File { get; set; }
        public DateTime? CapturedAt { get; set; }
    }

    public class IngestItemResponseDto
    {
        public int ItemId { get; set; }
        public int SessionId { get; set; }
        public int BinId { get; set; }
        public int UserId { get; set; }
        public string WasteType { get; set; } = string.Empty;
        public string PredictedLabel { get; set; } = string.Empty;
        public int Angle { get; set; }
        public decimal ConfidenceScore { get; set; }
        public int EstimatedPoints { get; set; }
        public DateTime WindowExpiresAt { get; set; }
        public decimal BinFillLevel { get; set; }
        public string BinStatus { get; set; } = string.Empty;
    }

    public class BinHeartbeatRequestDto
    {
        [Range(0, 100, ErrorMessage = "fillLevel must be between 0 and 100.")]
        public decimal? FillLevel { get; set; }

        public DateTime? CapturedAt { get; set; }
    }

    public class BinHeartbeatResponseDto
    {
        public int BinId { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal FillLevel { get; set; }
        public DateTime LastHeartbeatAt { get; set; }
    }
}
