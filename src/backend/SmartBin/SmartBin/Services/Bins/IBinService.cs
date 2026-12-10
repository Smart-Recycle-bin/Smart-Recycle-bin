using SmartBin.Dtos.Bins;
using SmartBin.Dtos.Common;

namespace SmartBin.Services.Bins
{
    public interface IBinService
    {
        Task<List<CitizenBinDto>> GetNearbyBinsAsync(double? lat, double? lng, double? radiusKm);
        Task<BinDetailsDto> GetBinDetailsAsync(int binId, string userRole);
        Task<List<SearchBinDto>> SearchBinsAsync(string query, double? lat, double? lng, int limit);
        Task<(List<AdminBinDto> Items, PaginationMetaDto Meta)> GetAdminBinsAsync(
            string? search, string? district, string? status, int? collectorId,
            int page, int pageSize, string? sortBy, string? sortDir);
        Task<(List<BinMapItemDto> Items, BinMapMetaDto Meta)> GetMapBinsAsync(
            string? region, string? status, string? bbox);
        Task<RegisterBinResponseDto> RegisterBinAsync(RegisterBinRequestDto request, int actorAdminId, CancellationToken cancellationToken = default);
        Task<UpdateBinMetadataResponseDto> UpdateBinMetadataAsync(int binId, UpdateBinMetadataRequestDto request, int actorAdminId, CancellationToken cancellationToken = default);
        Task<AssignBinResponseDto> AssignCollectorAsync(int binId, AssignBinRequestDto request, int actorAdminId, CancellationToken cancellationToken = default);
        Task<ServiceBinResponseDto> ServiceBinAsync(int binId, int collectorId, CancellationToken cancellationToken = default);
        Task<List<CollectorBinDto>> GetCollectorBinsAsync(int collectorId, CancellationToken cancellationToken = default);
        Task<CollectorBinDetailsDto> GetCollectorBinDetailsAsync(int binId, int collectorId, CancellationToken cancellationToken = default);
        Task<List<CollectorAssignedBinDto>> GetCollectorAssignedBinsAsync(int collectorId, CancellationToken cancellationToken = default);
        Task<CollectorAssignedBinDto> GetCollectorAssignedBinDetailsAsync(int binId, int collectorId, CancellationToken cancellationToken = default);
    }

    public interface IIngestionService
    {
        Task<IngestItemResponseDto> IngestItemAsync(int sessionId, IngestItemRequestDto request, string? deviceKey);
        Task<IngestItemResponseDto> IngestItemByBinAsync(string binIdentifier, IngestBinItemRequestDto request, string? deviceKey);
        Task<BinHeartbeatResponseDto> RecordHeartbeatAsync(string binIdentifier, BinHeartbeatRequestDto? request, string? deviceKey);
    }
}
