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
}
