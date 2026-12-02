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
}
