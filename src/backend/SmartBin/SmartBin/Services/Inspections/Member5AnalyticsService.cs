using SmartBin.Dtos.Bins;
using SmartBin.Models.Constants;
using SmartBin.Repositories.Inspections;
using SmartBin.Services.Bins;

namespace SmartBin.Services.Inspections
{
    public class Member5AnalyticsService : IMember5AnalyticsService
    {
        private readonly IAdminInspectionRepository _inspectionRepository;

        public Member5AnalyticsService(IAdminInspectionRepository inspectionRepository)
        {
            _inspectionRepository = inspectionRepository;
        }

        public async Task<AdminBinSummaryDto> GetAdminBinSummaryAsync()
        {
            var summary = await _inspectionRepository.GetSummaryAsync();

            return new AdminBinSummaryDto
            {
                LabelledImages = summary.ReviewedCount,
                PendingReviews = summary.PendingReviewCount,
                ReviewedReports = summary.ReviewedCount,
                ImagesUntilNextRetraining = Math.Max(0, CatalogSettings.RetrainingThreshold - summary.ReviewedCount),
                NextRetrainingThreshold = CatalogSettings.RetrainingThreshold
            };
        }
    }
}
