using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SmartBin.Dtos.Bins;
using SmartBin.Models;
using SmartBin.Models.Constants;
using SmartBin.Repositories;
using SmartBin.Repositories.Bins;
using SmartBin.Services.Notifications;

namespace SmartBin.Services.Bins
{
    public class IngestionService : IIngestionService
    {
        private readonly IBinRepository _binRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ISessionCoordinationService _sessionService;
        private readonly IClassificationAdapter _classificationAdapter;
        private readonly IStorageService _storageService;
        private readonly IConfiguration _configuration;
        private readonly INotificationService _notificationService;
        private readonly IAdminNotificationService _adminNotificationService;
        private readonly ILogger<IngestionService> _logger;

        public IngestionService(
            IBinRepository binRepository,
            IUnitOfWork unitOfWork,
            ISessionCoordinationService sessionService,
            IClassificationAdapter classificationAdapter,
            IStorageService storageService,
            IConfiguration configuration,
            INotificationService notificationService,
            IAdminNotificationService adminNotificationService,
            ILogger<IngestionService> logger)
        {
            _binRepository = binRepository;
            _unitOfWork = unitOfWork;
            _sessionService = sessionService;
            _classificationAdapter = classificationAdapter;
            _storageService = storageService;
            _configuration = configuration;
            _notificationService = notificationService;
            _adminNotificationService = adminNotificationService;
            _logger = logger;
        }

        public async Task<IngestItemResponseDto> IngestItemAsync(int sessionId, IngestItemRequestDto request, string? deviceKey)
        {
            ValidateDeviceKeyIfConfigured(deviceKey);
            var activeSession = await _sessionService.EnsureSessionActiveAsync(sessionId);
            return await IngestForSessionCoreAsync(activeSession, request.Image, request.CapturedAt);
        }

        public async Task<IngestItemResponseDto> IngestItemByBinAsync(string binIdentifier, IngestBinItemRequestDto request, string? deviceKey)
        {
            ValidateDeviceKeyIfConfigured(deviceKey);

            var bin = await _binRepository.GetByIdentifierAsync(binIdentifier);
            if (bin == null)
            {
                throw new ApiException(404, "BIN_NOT_FOUND", "Bin not found.");
            }

            var activeSession = await _sessionService.ResolveActiveSessionForBinAsync(bin.BinId);
            var imageFile = request.Image ?? request.File;
            return await IngestForSessionCoreAsync(activeSession, imageFile, request.CapturedAt ?? DateTime.UtcNow);
        }

        public async Task<BinHeartbeatResponseDto> RecordHeartbeatAsync(
            string binIdentifier,
            BinHeartbeatRequestDto? request,
            string? deviceKey)
        {
            ValidateDeviceKeyIfConfigured(deviceKey);

            var bin = await _binRepository.GetByIdentifierAsync(binIdentifier);
            if (bin == null)
            {
                throw new ApiException(404, "BIN_NOT_FOUND", "Bin not found.");
            }

            if (request?.FillLevel is decimal requestedFill && (requestedFill < 0m || requestedFill > 100m))
            {
                throw new ApiException(400, "VALIDATION_ERROR", "fillLevel must be between 0 and 100.");
            }

            var previousFillLevel = bin.FillLevel;
            if (request?.FillLevel is decimal validFill)
            {
                bin.FillLevel = decimal.Round(validFill, 2);
            }

            var heartbeatAt = DateTime.UtcNow;
            bin.Status = SmartBinCapacity.DeriveOperationalStatus(bin.FillLevel);
            bin.LastHeartbeatAt = heartbeatAt;

            _binRepository.Update(bin);
            await _unitOfWork.SaveChangesAsync();

            await NotifyThresholdCrossingsAsync(bin, previousFillLevel, bin.FillLevel);

            return new BinHeartbeatResponseDto
            {
                BinId = bin.BinId,
                Status = bin.Status,
                FillLevel = bin.FillLevel,
                LastHeartbeatAt = heartbeatAt
            };
        }

        private void ValidateDeviceKeyIfConfigured(string? deviceKey)
        {
            var expectedKey = _configuration["DeviceIngestion:ApiKey"];
            if (!string.IsNullOrWhiteSpace(expectedKey) &&
                !string.Equals(deviceKey, expectedKey, StringComparison.Ordinal))
            {
                throw new ApiException(401, "UNAUTHORIZED", "Invalid or missing X-Device-Key.");
            }
        }

        private async Task<IngestItemResponseDto> IngestForSessionCoreAsync(
            ActiveSessionContext sessionContext,
            IFormFile? image,
            DateTime capturedAt)
        {
            if (image == null || image.Length == 0)
            {
                throw new ApiException(400, "VALIDATION_ERROR", "An image file is required.");
            }

            var contentType = (image.ContentType ?? string.Empty).ToLowerInvariant();
            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png" };
            if (!string.IsNullOrEmpty(contentType) && !allowedTypes.Contains(contentType))
            {
                throw new ApiException(400, "VALIDATION_ERROR", "Only JPEG and PNG images are supported.");
            }

            using var stream = image.OpenReadStream();
            var classification = await _classificationAdapter.ClassifyImageAsync(image, stream);

            if (classification == null || string.IsNullOrWhiteSpace(classification.WasteType))
            {
                throw new ApiException(400, "CLASSIFICATION_FAILED", "The model could not produce a confident classification.");
            }

            var wasteType = await _binRepository.GetWasteTypeByNameAsync(classification.WasteType)
                ?? await _binRepository.GetDefaultWasteTypeAsync()
                ?? new WasteType { WasteTypeId = 1, Name = WasteTypeNames.Plastic, BasePoints = 15 };

            var imagePath = await _storageService.UploadFileAsync(image, "recycled-items");

            var disposalItem = new DisposalItem
            {
                SessionId = sessionContext.SessionId,
                WasteTypeId = wasteType.WasteTypeId,
                Image = imagePath,
                DetectedAt = capturedAt == default ? DateTime.UtcNow : capturedAt,
                EstimatedPoints = wasteType.BasePoints,
                AIConfidence = classification.ConfidenceScore
            };

            decimal previousFillLevel = 0m;
            decimal updatedFillLevel = 0m;
            string updatedBinStatus = SmartBinStatus.Available;
            Models.SmartBin? trackedBin = null;

            DateTime windowExpiresAt;
            await _unitOfWork.BeginTransactionAsync();
            try
            {
                await _binRepository.AddDisposalItemAsync(disposalItem);
                await _unitOfWork.SaveChangesAsync();

                trackedBin = await _binRepository.GetByIdAsync(sessionContext.BinId);
                if (trackedBin != null)
                {
                    previousFillLevel = trackedBin.FillLevel;
                    var lastServicedAt = await _binRepository.GetLatestServicedAtAsync(trackedBin.BinId);
                    var countsByBin = await _binRepository.GetActiveItemCountsSinceServiceAsync(
                        new Dictionary<int, DateTime?> { [trackedBin.BinId] = lastServicedAt });

                    var wasteCounts = countsByBin.TryGetValue(trackedBin.BinId, out var counts)
                        ? counts
                        : null;

                    var maxCompartmentFill = WasteTypeNames.All.Max(type =>
                    {
                        var itemCount = wasteCounts != null && wasteCounts.TryGetValue(type, out var c) ? c : 0;
                        return SmartBinCapacity.ComputeCompartmentFillPercent(itemCount);
                    });

                    updatedFillLevel = maxCompartmentFill;
                    updatedBinStatus = SmartBinCapacity.DeriveOperationalStatus(updatedFillLevel);

                    trackedBin.FillLevel = updatedFillLevel;
                    trackedBin.Status = updatedBinStatus;
                    trackedBin.LastHeartbeatAt = DateTime.UtcNow;
                    _binRepository.Update(trackedBin);
                    await _unitOfWork.SaveChangesAsync();
                }

                windowExpiresAt = await _sessionService.ExtendSessionWindowAsync(sessionContext.SessionId, extendSeconds: 60);
                await _unitOfWork.CommitTransactionAsync();
            }
            catch
            {
                await _unitOfWork.RollbackTransactionAsync();
                throw;
            }

            await _sessionService.NotifyItemIngestedAsync(
                sessionContext.SessionId,
                disposalItem.ItemId,
                wasteType.Name,
                disposalItem.EstimatedPoints,
                windowExpiresAt);

            if (trackedBin != null)
            {
                await NotifyThresholdCrossingsAsync(trackedBin, previousFillLevel, updatedFillLevel);
            }

            return new IngestItemResponseDto
            {
                ItemId = disposalItem.ItemId,
                SessionId = sessionContext.SessionId,
                BinId = sessionContext.BinId,
                UserId = sessionContext.UserId,
                WasteType = wasteType.Name,
                PredictedLabel = string.IsNullOrWhiteSpace(classification.PredictedLabel)
                    ? WasteClassificationMapping.ToModelLabel(wasteType.Name)
                    : classification.PredictedLabel,
                Angle = classification.Angle != 0 || string.Equals(wasteType.Name, WasteTypeNames.Paper, StringComparison.OrdinalIgnoreCase)
                    ? classification.Angle
                    : WasteClassificationMapping.ToBinAngle(wasteType.Name),
                ConfidenceScore = classification.ConfidenceScore,
                EstimatedPoints = disposalItem.EstimatedPoints,
                BinFillLevel = updatedFillLevel,
                BinStatus = updatedBinStatus,
                WindowExpiresAt = windowExpiresAt
            };
        }

        private async Task NotifyThresholdCrossingsAsync(
            Models.SmartBin bin,
            decimal previousFillLevel,
            decimal updatedFillLevel)
        {
            var crossedOverflow = previousFillLevel < SmartBinCapacity.OverflowPercent &&
                                  updatedFillLevel >= SmartBinCapacity.OverflowPercent;
            var crossedCloseToFill = previousFillLevel < SmartBinCapacity.CloseToFillPercent &&
                                     updatedFillLevel >= SmartBinCapacity.CloseToFillPercent;

            if (!crossedOverflow && !crossedCloseToFill)
            {
                return;
            }

            var binLabel = string.IsNullOrWhiteSpace(bin.Name) ? $"Bin#{bin.BinId:D3}" : bin.Name;

            try
            {
                if (crossedOverflow)
                {
                    if (bin.CollectorId.HasValue)
                    {
                        await _notificationService.SendToUserAsync(
                            bin.CollectorId.Value,
                            $"Critical Fill Alert: {binLabel}",
                            $"{binLabel} reached {updatedFillLevel:0.#}% capacity and requires immediate servicing.",
                            AdminNotificationTypes.Danger,
                            "SmartBin",
                            bin.BinId.ToString());
                    }

                    await _adminNotificationService.PublishToAdminsAsync(
                        $"Bin Overflow Alert: {binLabel}",
                        $"{binLabel} reached {updatedFillLevel:0.#}% capacity ({SmartBinStatus.NeedsService95}).",
                        AdminNotificationTypes.Danger,
                        AdminNotificationSources.BinOverflow,
                        bin.BinId.ToString());
                }
                else if (bin.CollectorId.HasValue)
                {
                    await _notificationService.SendToUserAsync(
                        bin.CollectorId.Value,
                        $"Bin Nearly Full: {binLabel}",
                        $"{binLabel} reached {updatedFillLevel:0.#}% capacity and needs collection soon.",
                        AdminNotificationTypes.Warning,
                        "SmartBin",
                        bin.BinId.ToString());
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to dispatch fill-threshold notifications for Bin {BinId}.", bin.BinId);
            }
        }
    }
}
