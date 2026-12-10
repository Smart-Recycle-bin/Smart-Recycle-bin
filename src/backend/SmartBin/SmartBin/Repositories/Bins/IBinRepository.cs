using SmartBin.Dtos.Bins;
using SmartBin.Models;

namespace SmartBin.Repositories.Bins
{
    public interface IBinRepository
    {
        Task<Models.SmartBin?> GetByIdAsync(int binId, CancellationToken cancellationToken = default);
        Task<Models.SmartBin?> GetByIdentifierAsync(string identifier, CancellationToken cancellationToken = default);
        Task<Models.SmartBin?> GetByIdWithCollectorAsync(int binId, CancellationToken cancellationToken = default);
        Task<List<Models.SmartBin>> GetAllForSpatialQueryAsync(CancellationToken cancellationToken = default);
        Task<List<Models.SmartBin>> GetNearbyCandidateBinsAsync(
            decimal? minLat,
            decimal? maxLat,
            decimal? minLng,
            decimal? maxLng,
            CancellationToken cancellationToken = default);
        Task<List<Models.SmartBin>> SearchBinsForCitizenAsync(
            string normalizedQuery,
            int? maxItemsWhenUnordered,
            CancellationToken cancellationToken = default);
        Task<List<Models.SmartBin>> GetByCollectorIdAsync(int collectorId, int maxItems, CancellationToken cancellationToken = default);
        Task<Models.SmartBin?> GetAssignedToCollectorAsync(int binId, int collectorId, CancellationToken cancellationToken = default);
        Task<List<CollectorAssignedBinDto>> GetCollectorAssignedBinsAsync(int collectorId, int maxItems, CancellationToken cancellationToken = default);
        Task<CollectorAssignedBinDto?> GetCollectorAssignedBinDetailsAsync(int binId, int collectorId, CancellationToken cancellationToken = default);
        Task<Dictionary<int, Dictionary<string, int>>> GetActiveItemCountsSinceServiceAsync(IReadOnlyDictionary<int, DateTime?> lastServicedByBin, CancellationToken cancellationToken = default);
        Task<DateTime?> GetLatestServicedAtAsync(int binId, CancellationToken cancellationToken = default);
        Task<(List<AdminBinDto> Items, int TotalItems)> GetAdminBinsPagedAsync(
            string? search,
            string? district,
            string? status,
            int? collectorId,
            int page,
            int pageSize,
            string? sortBy,
            string? sortDir,
            CancellationToken cancellationToken = default);
        Task<(List<BinMapItemDto> Items, int TotalItems)> GetMapBinsAsync(
            string? region,
            IReadOnlyCollection<string>? statuses,
            decimal? south,
            decimal? west,
            decimal? north,
            decimal? east,
            int maxItems,
            CancellationToken cancellationToken = default);
        Task<bool> ExistsSerialNumberOrQrAsync(string serialNumber, string qrCode, int? excludeBinId = null, CancellationToken cancellationToken = default);
        Task AddAsync(Models.SmartBin bin, CancellationToken cancellationToken = default);
        void Update(Models.SmartBin bin);
        Task AddServiceRecordAsync(ServiceRecord record, CancellationToken cancellationToken = default);
        Task AddDisposalItemAsync(DisposalItem item, CancellationToken cancellationToken = default);
        Task<WasteType?> GetWasteTypeByNameAsync(string name, CancellationToken cancellationToken = default);
        Task<WasteType?> GetDefaultWasteTypeAsync(CancellationToken cancellationToken = default);
        Task<List<WasteType>> GetAllWasteTypesAsync(CancellationToken cancellationToken = default);
        Task<Dictionary<int, WasteType>> GetWasteTypesDictionaryAsync(CancellationToken cancellationToken = default);
        Task<int> MarkOverdueBinsOfflineAsync(DateTime threshold, CancellationToken cancellationToken = default);
        Task<List<(int BinId, string? Name, string? District)>> MarkOverdueBinsOfflineWithDetailsAsync(DateTime threshold, CancellationToken cancellationToken = default);
    }
}
