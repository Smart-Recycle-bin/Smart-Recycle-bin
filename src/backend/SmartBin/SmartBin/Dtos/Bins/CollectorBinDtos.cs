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

    /// <summary>
    /// Full operational summary/details of an assigned bin for Collector mobile map, list, and details views.
    /// </summary>
    public class CollectorAssignedBinDto
    {
        public int BinId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public string? Area { get; set; }
        public string? District { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal FillLevel { get; set; }
        public decimal? CapacityThresholdKg { get; set; }
        public bool CloseToFillAlert { get; set; }
        public bool OverflowAlert { get; set; }
        public DateTime? PredictedFullAt { get; set; }
        public DateTime? LastServicedAt { get; set; }
        public DateTime? AssignedAt { get; set; }
        public List<CollectorBinCompartmentDto> Compartments { get; set; } = new();
    }

    /// <summary>
    /// Per-waste-type compartment fill count and percentage (20 items = 100% per type).
    /// </summary>
    public class CollectorBinCompartmentDto
    {
        public string WasteType { get; set; } = string.Empty;
        public int ItemCount { get; set; }
        public int Capacity { get; set; }
        public decimal FillLevel { get; set; }
    }
}
