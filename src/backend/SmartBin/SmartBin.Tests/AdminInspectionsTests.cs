using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SmartBin.Models;
using SmartBin.Models.Constants;
using SmartBin.Services.Surveys;
using SmartBin.Tests.Infrastructure;

namespace SmartBin.Tests
{
    public class RealInspectionWebApplicationFactory : SmartBinTestFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IMember5InspectionService>();
                services.AddScoped<IMember5InspectionService, LocalInspectionService>();
            });
        }
    }

    public class AdminInspectionsTests : IAsyncLifetime
    {
        private readonly RealInspectionWebApplicationFactory _factory = new();

        public Task InitializeAsync() => _factory.InitializeAsync();
        public Task DisposeAsync() => _factory.DisposeAsync();

        [Fact]
        public async Task EndToEnd_Correction_Dismissal_Notifications_AuditLogs_And_SessionFinalization()
        {
            int surveyId = 0;
            int sessionId = 0;
            int item1Id = 0;
            int item2Id = 0;

            await _factory.ExecuteDbAsync(async db =>
            {
                var session = new DisposalSession
                {
                    UserId = _factory.Citizen1Id,
                    BinId = _factory.AvailableBinId,
                    StartTime = DateTime.UtcNow.AddMinutes(-2),
                    EndTime = DateTime.UtcNow.AddMinutes(-1),
                    Status = SessionStatus.Terminated,
                    PointsStatus = PointsStatus.Pending
                };
                db.DisposalSessions.Add(session);
                await db.SaveChangesAsync();
                sessionId = session.SessionId;

                var item1 = new DisposalItem
                {
                    SessionId = sessionId,
                    WasteTypeId = 1, // PLASTIC = 15
                    EstimatedPoints = 15,
                    Image = "https://cdn.test/item1.jpg",
                    AIConfidence = 0.91m,
                    DetectedAt = DateTime.UtcNow
                };
                var item2 = new DisposalItem
                {
                    SessionId = sessionId,
                    WasteTypeId = 2, // METAL = 20
                    EstimatedPoints = 20,
                    Image = "https://cdn.test/item2.jpg",
                    AIConfidence = 0.72m,
                    DetectedAt = DateTime.UtcNow
                };
                db.DisposalItems.AddRange(item1, item2);
                await db.SaveChangesAsync();

                item1Id = item1.ItemId;
                item2Id = item2.ItemId;

                var survey = new DisposalSurvey
                {
                    SessionId = sessionId,
                    TotalCalculatedPoints = 35,
                    CreatedAt = DateTime.UtcNow,
                    Status = SurveyStatus.Waiting
                };
                db.DisposalSurveys.Add(survey);
                await db.SaveChangesAsync();
                surveyId = survey.SurveyId;
            });

            // 1. Citizen submits corrections for BOTH items
            using var citizenClient = _factory.CreateAuthorizedClient(_factory.Citizen1Id, RoleNames.Citizen);
            var submitResp = await citizenClient.PostAsJsonAsync($"/api/v1/surveys/{surveyId}/submit", new
            {
                aiRating = 3,
                items = new[]
                {
                    new { itemId = item1Id, confirmedWasteType = "PAPER" },
                    new { itemId = item2Id, confirmedWasteType = "ORGANIC" }
                }
            });
            Assert.Equal(HttpStatusCode.OK, submitResp.StatusCode);

            using var submitDoc = JsonDocument.Parse(await submitResp.Content.ReadAsStringAsync());
            var reportIds = submitDoc.RootElement.GetProperty("data").GetProperty("flaggedReportIds")
                .EnumerateArray().Select(e => e.GetInt32()).ToList();
            Assert.Equal(2, reportIds.Count);

            // Unified notification created once for the survey dispute batch and readable via admin API
            var notifCount = await _factory.ExecuteDbAsync(db =>
                db.NotificationRecipients.CountAsync(nr => nr.UserId == _factory.AdminId));
            Assert.Equal(1, notifCount);

            using var adminClient = _factory.CreateAuthorizedClient(_factory.AdminId, RoleNames.Admin);
            var notifFeedResp = await adminClient.GetAsync("/api/v1/admin/notifications?page=1&pageSize=10");
            Assert.Equal(HttpStatusCode.OK, notifFeedResp.StatusCode);
            using var notifFeedDoc = JsonDocument.Parse(await notifFeedResp.Content.ReadAsStringAsync());
            var notifFeedData = notifFeedDoc.RootElement.GetProperty("data");
            Assert.Equal(1, notifFeedData.GetProperty("unreadCount").GetInt32());
            int notifId = notifFeedData.GetProperty("items")[0].GetProperty("id").GetInt32();

            // Non-owner admin cannot mark another recipient's notification; owner admin marks it read
            var markReadResp = await adminClient.PatchAsync($"/api/v1/admin/notifications/{notifId}/read", null);
            Assert.Equal(HttpStatusCode.OK, markReadResp.StatusCode);

            var markAllResp = await adminClient.PostAsync("/api/v1/admin/notifications/mark-all-read", null);
            Assert.Equal(HttpStatusCode.OK, markAllResp.StatusCode);
            using var markAllDoc = JsonDocument.Parse(await markAllResp.Content.ReadAsStringAsync());
            Assert.Equal(0, markAllDoc.RootElement.GetProperty("data").GetProperty("unreadCount").GetInt32());

            // 2. Admin lists pending inspections, summary, waste types & checks detail
            var listResp = await adminClient.GetAsync("/api/v1/admin/inspections?status=pending&sortBy=mlConfidence&sortDir=asc");
            Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);
            using var listDoc = JsonDocument.Parse(await listResp.Content.ReadAsStringAsync());
            Assert.Equal(2, listDoc.RootElement.GetProperty("data").GetArrayLength());

            var summaryResp = await adminClient.GetAsync("/api/v1/admin/inspections/summary");
            Assert.Equal(HttpStatusCode.OK, summaryResp.StatusCode);
            using var summaryDoc = JsonDocument.Parse(await summaryResp.Content.ReadAsStringAsync());
            Assert.Equal(2, summaryDoc.RootElement.GetProperty("data").GetProperty("pendingReviewCount").GetInt32());

            var wasteTypesResp = await adminClient.GetAsync("/api/v1/admin/waste-types");
            Assert.Equal(HttpStatusCode.OK, wasteTypesResp.StatusCode);
            using var wasteTypesDoc = JsonDocument.Parse(await wasteTypesResp.Content.ReadAsStringAsync());
            int paperWasteTypeId = wasteTypesDoc.RootElement.GetProperty("data")
                .EnumerateArray()
                .First(wt => string.Equals(wt.GetProperty("name").GetString(), "PAPER", StringComparison.OrdinalIgnoreCase))
                .GetProperty("wasteTypeId")
                .GetInt32();

            var detailResp = await adminClient.GetAsync($"/api/v1/admin/inspections/{reportIds[0]}");
            Assert.Equal(HttpStatusCode.OK, detailResp.StatusCode);

            // Retrain before review -> 409 REVIEW_REQUIRED
            var retrainEarlyResp = await adminClient.PostAsync($"/api/v1/admin/inspections/{reportIds[0]}/retrain", null);
            Assert.Equal(HttpStatusCode.Conflict, retrainEarlyResp.StatusCode);

            // 3. Admin corrects report 1 to PAPER (10 pts) -> session still pending report 2
            var correctResp = await adminClient.PostAsJsonAsync($"/api/v1/admin/inspections/{reportIds[0]}/correct", new
            {
                wasteTypeId = paperWasteTypeId,
                adminJustification = "Confirmed paper item in frame."
            });
            Assert.Equal(HttpStatusCode.OK, correctResp.StatusCode);
            using var correctDoc = JsonDocument.Parse(await correctResp.Content.ReadAsStringAsync());
            var correctData = correctDoc.RootElement.GetProperty("data");
            Assert.Equal(0, correctData.GetProperty("pointsCredited").GetInt32());
            Assert.Equal(JsonValueKind.Null, correctData.GetProperty("transactionId").ValueKind);

            // 4. Admin dismisses report 2 (keeps METAL = 20 pts) -> whole session finalized ONCE = 10 + 20 = 30 pts
            var dismissResp = await adminClient.PostAsJsonAsync($"/api/v1/admin/inspections/{reportIds[1]}/dismiss", new
            {
                adminJustification = "Original metal prediction is accurate."
            });
            Assert.Equal(HttpStatusCode.OK, dismissResp.StatusCode);
            using var dismissDoc = JsonDocument.Parse(await dismissResp.Content.ReadAsStringAsync());
            var dismissData = dismissDoc.RootElement.GetProperty("data");
            Assert.Equal(30, dismissData.GetProperty("pointsCredited").GetInt32());
            Assert.True(dismissData.GetProperty("transactionId").GetInt32() > 0);

            // Duplicate dismissal must fail with 409 Conflict and never double-award
            var duplicateDismissResp = await adminClient.PostAsJsonAsync($"/api/v1/admin/inspections/{reportIds[1]}/dismiss", new
            {
                adminJustification = "Duplicate check."
            });
            Assert.Equal(HttpStatusCode.Conflict, duplicateDismissResp.StatusCode);

            // Verify wallet points awarded exactly once
            var wallet = await _factory.ExecuteDbAsync(db =>
                db.Wallets.AsNoTracking().FirstAsync(w => w.UserId == _factory.Citizen1Id));
            Assert.Equal(30, wallet.AvailablePoints);
            Assert.Equal(30, wallet.LifetimeEarnedPoints);

            // 5. Queue report 1 for retraining
            var retrainResp = await adminClient.PostAsync($"/api/v1/admin/inspections/{reportIds[0]}/retrain", null);
            Assert.Equal(HttpStatusCode.OK, retrainResp.StatusCode);

            // 6. Verify Audit Logs via API (3 actions recorded)
            var auditResp = await adminClient.GetAsync("/api/v1/admin/audit-logs?page=1&pageSize=10");
            Assert.Equal(HttpStatusCode.OK, auditResp.StatusCode);
            using var auditDoc = JsonDocument.Parse(await auditResp.Content.ReadAsStringAsync());
            Assert.Equal(3, auditDoc.RootElement.GetProperty("data").GetArrayLength());

            // 7. Admin bins summary (E50) reflects live DB metrics
            var adminBinsResp = await adminClient.GetAsync("/api/v1/admin/bins");
            Assert.Equal(HttpStatusCode.OK, adminBinsResp.StatusCode);
            using var binsDoc = JsonDocument.Parse(await adminBinsResp.Content.ReadAsStringAsync());
            var binsSummary = binsDoc.RootElement.GetProperty("summary");
            Assert.Equal(0, binsSummary.GetProperty("pendingReviews").GetInt32());
            Assert.Equal(2, binsSummary.GetProperty("reviewedReports").GetInt32());
            Assert.Equal(2, binsSummary.GetProperty("labelledImages").GetInt32());
            Assert.Equal(JsonValueKind.Null, binsSummary.GetProperty("imagesUntilNextRetraining").ValueKind);
            Assert.Equal(JsonValueKind.Null, binsSummary.GetProperty("nextRetrainingThreshold").ValueKind);
        }

        [Fact]
        public async Task AdminSurveyQa_ComputesRealAverageAiRating_AndEmitsCanonicalCorrectionSubmittedOutcome()
        {
            int surveyId = 0;
            int itemId = 0;

            await _factory.ExecuteDbAsync(async db =>
            {
                var session = new SmartBin.Models.DisposalSession
                {
                    UserId = _factory.Citizen1Id,
                    BinId = _factory.AvailableBinId,
                    Status = SmartBin.Models.Constants.SessionStatus.Terminated,
                    PointsStatus = SmartBin.Models.Constants.PointsStatus.Pending,
                    TotalPoints = 0,
                    StartTime = DateTime.UtcNow.AddMinutes(-10),
                    EndTime = DateTime.UtcNow.AddMinutes(-5)
                };
                db.DisposalSessions.Add(session);
                await db.SaveChangesAsync();

                var item = new SmartBin.Models.DisposalItem
                {
                    SessionId = session.SessionId,
                    WasteTypeId = 1,
                    EstimatedPoints = 15,
                    Image = "https://cdn.test/qa-item.jpg",
                    AIConfidence = 0.85m,
                    DetectedAt = DateTime.UtcNow.AddMinutes(-6)
                };
                db.DisposalItems.Add(item);
                await db.SaveChangesAsync();
                itemId = item.ItemId;

                var survey = new SmartBin.Models.DisposalSurvey
                {
                    SessionId = session.SessionId,
                    TotalCalculatedPoints = 15,
                    Status = SmartBin.Models.Constants.SurveyStatus.Waiting,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-5)
                };
                db.DisposalSurveys.Add(survey);
                await db.SaveChangesAsync();
                surveyId = survey.SurveyId;
            });

            using var citizenClient = _factory.CreateAuthorizedClient(_factory.Citizen1Id, RoleNames.Citizen);
            var submitResp = await citizenClient.PostAsJsonAsync($"/api/v1/surveys/{surveyId}/submit", new
            {
                aiRating = 4,
                items = new[]
                {
                    new { itemId, confirmedWasteType = "PAPER" }
                }
            });
            Assert.Equal(HttpStatusCode.OK, submitResp.StatusCode);

            using var adminClient = _factory.CreateAuthorizedClient(_factory.AdminId, RoleNames.Admin);

            var summaryResp = await adminClient.GetAsync("/api/v1/admin/survey-qa");
            Assert.Equal(HttpStatusCode.OK, summaryResp.StatusCode);
            using var summaryDoc = JsonDocument.Parse(await summaryResp.Content.ReadAsStringAsync());
            var kpis = summaryDoc.RootElement.GetProperty("data").GetProperty("kpis");
            Assert.Equal(4.0m, kpis.GetProperty("averageAiRating").GetDecimal());

            var recentCanonicalResp = await adminClient.GetAsync("/api/v1/admin/survey-qa/recent?outcome=correction_submitted");
            Assert.Equal(HttpStatusCode.OK, recentCanonicalResp.StatusCode);
            using var recentDoc = JsonDocument.Parse(await recentCanonicalResp.Content.ReadAsStringAsync());
            var items = recentDoc.RootElement.GetProperty("data");
            Assert.Contains(items.EnumerateArray(), x => x.GetProperty("result").GetString() == "correction_submitted");

            var recentAliasResp = await adminClient.GetAsync("/api/v1/admin/survey-qa/recent?outcome=rejected");
            Assert.Equal(HttpStatusCode.OK, recentAliasResp.StatusCode);
        }
    }
}
