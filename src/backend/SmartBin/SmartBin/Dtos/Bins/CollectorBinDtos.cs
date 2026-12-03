namespace SmartBin.Dtos.Bins
{
    /// <summary>
    /// E62 — Result of a collector marking an assigned bin as serviced.
    /// </summary>
    public class ServiceBinResponseDto
    {
        public int BinId { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal FillLevel { get; set; }
        public DateTime ServicedAt { get; set; }
    }

    /// <summary>
    /// E63-A — One bin in the authenticated collector's assigned-bins list.
    /// </summary>
    public class CollectorBinDto
    {
        public int BinId { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal FillLevel { get; set; }
        public bool OverflowAlert { get; set; }
    }

    /// <summary>
    /// E63-B — Full details of one bin assigned to the authenticated collector.
    /// </summary>
    public class CollectorBinDetailsDto
    {
        public int BinId { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal FillLevel { get; set; }
        public DateTime? PredictedFullAt { get; set; }
        public bool OverflowAlert { get; set; }
    }
}
