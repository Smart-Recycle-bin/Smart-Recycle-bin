using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SmartBin.Common;
using SmartBin.Models;
using SmartBin.Models.Constants;
using SmartBin.Services;
using SmartBin.Services.Bins;
using SmartBin.Services.Sessions;
using SmartBin.Tests.Infrastructure;

namespace SmartBin.Tests
{
    public class IngestionIntegrationTests : IAsyncLifetime
    {
        private readonly SmartBinTestFactory _factory = new();

        public Task InitializeAsync() => _factory.InitializeAsync();
        public Task DisposeAsync() => _factory.DisposeAsync();

        [Fact]
        public async Task IngestItem_ActiveSession_PersistsItemExtendsWindowAndEmitsSignalREvents()
        {
            int sessionId = await CreateSessionAsync(DateTime.UtcNow.AddSeconds(15));
            var initialExpiry = await _factory.ExecuteDbAsync(db =>
                db.DisposalSessions.Where(s => s.SessionId == sessionId).Select(s => s.WindowExpiresAt).FirstAsync());

            var token = _factory.GenerateToken(_factory.Citizen1Id, "USER_CITIZEN");
            await using var hub = _factory.CreateHubConnection(token);

            ItemReceivedEventDto? receivedItemEvent = null;
            SessionWindowUpdatedEventDto? windowEvent = null;
            var eventsSignal = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            hub.On<ItemReceivedEventDto>("ItemReceived", payload =>
            {
                receivedItemEvent = payload;
                if (windowEvent != null) eventsSignal.TrySetResult(true);
            });
            hub.On<SessionWindowUpdatedEventDto>("SessionWindowUpdated", payload =>
            {
                windowEvent = payload;
                if (receivedItemEvent != null) eventsSignal.TrySetResult(true);
            });

            await hub.StartAsync();
            await hub.InvokeAsync("JoinSession", sessionId);

            using var deviceClient = _factory.CreateClient();
            using var form = CreateImageForm("metal_can.jpg");
            deviceClient.DefaultRequestHeaders.Add("X-Device-Key", "device-secret");

            var response = await deviceClient.PostAsync($"/api/v1/sessions/{sessionId}/items", form);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var data = doc.RootElement.GetProperty("data");
            int itemId = data.GetProperty("itemId").GetInt32();
            var newExpiry = data.GetProperty("windowExpiresAt").GetDateTime().ToUniversalTime();

            Assert.Equal("METAL", data.GetProperty("wasteType").GetString());
            Assert.Equal(20, data.GetProperty("estimatedPoints").GetInt32());
            Assert.True(newExpiry > initialExpiry!.Value.AddSeconds(30));

            var completed = await Task.WhenAny(eventsSignal.Task, Task.Delay(5000));
            Assert.Equal(eventsSignal.Task, completed);

            Assert.NotNull(receivedItemEvent);
            Assert.Equal(itemId, receivedItemEvent!.ItemId);
            Assert.Equal("METAL", receivedItemEvent.WasteType);
            Assert.Equal(20, receivedItemEvent.EstimatedPoints);

            Assert.NotNull(windowEvent);
            Assert.Equal(sessionId, windowEvent!.SessionId);
        }

        [Fact]
        public async Task IngestItem_ExpiredOrTerminatedSession_IsRejectedWith409()
        {
            int expiredSessionId = await CreateSessionAsync(DateTime.UtcNow.AddSeconds(-10));
            int terminatedSessionId = await CreateSessionAsync(DateTime.UtcNow.AddSeconds(60), SessionStatus.Terminated);

            using var deviceClient = _factory.CreateClient();
            deviceClient.DefaultRequestHeaders.Add("X-Device-Key", "device-secret");

            using var form1 = CreateImageForm("plastic_bottle.jpg");
            var expiredResp = await deviceClient.PostAsync($"/api/v1/sessions/{expiredSessionId}/items", form1);
            Assert.Equal(HttpStatusCode.Conflict, expiredResp.StatusCode);

            using var form2 = CreateImageForm("plastic_bottle.jpg");
            var terminatedResp = await deviceClient.PostAsync($"/api/v1/sessions/{terminatedSessionId}/items", form2);
            Assert.Equal(HttpStatusCode.Conflict, terminatedResp.StatusCode);
        }

        [Fact]
        public async Task IngestItem_FailedPersistenceOrStorage_DoesNotSendSignalREvents()
        {
            int sessionId = await CreateSessionAsync(DateTime.UtcNow.AddSeconds(30));
            var token = _factory.GenerateToken(_factory.Citizen1Id, "USER_CITIZEN");
            await using var hub = _factory.CreateHubConnection(token);

            bool anyEventReceived = false;
            hub.On<ItemReceivedEventDto>("ItemReceived", _ => anyEventReceived = true);
            hub.On<SessionWindowUpdatedEventDto>("SessionWindowUpdated", _ => anyEventReceived = true);

            await hub.StartAsync();
            await hub.InvokeAsync("JoinSession", sessionId);

            _factory.FakeStorage.ShouldFail = true;
            try
            {
                using var deviceClient = _factory.CreateClient();
                using var form = CreateImageForm("plastic.jpg");
                var response = await deviceClient.PostAsync($"/api/v1/sessions/{sessionId}/items", form);
                Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            }
            finally
            {
                _factory.FakeStorage.ShouldFail = false;
            }

            await Task.Delay(300);
            Assert.False(anyEventReceived);

            var itemCount = await _factory.ExecuteDbAsync(db =>
                db.DisposalItems.CountAsync(di => di.SessionId == sessionId));
            Assert.Equal(0, itemCount);
        }

        [Fact]
        public async Task IngestItem_ConcurrentSubmissions_BothPersistAndExpiryRemainsValidFuture()
        {
            int sessionId = await CreateSessionAsync(DateTime.UtcNow.AddSeconds(20));

            async Task<HttpResponseMessage> PostItemAsync(string fileName)
            {
                using var client = _factory.CreateClient();
                client.DefaultRequestHeaders.Add("X-Device-Key", "device-secret");
                using var form = CreateImageForm(fileName);
                return await client.PostAsync($"/api/v1/sessions/{sessionId}/items", form);
            }

            var responses = await Task.WhenAll(
                PostItemAsync("plastic_1.jpg"),
                PostItemAsync("paper_2.jpg"));

            Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));

            var items = await _factory.ExecuteDbAsync(db =>
                db.DisposalItems.AsNoTracking().Where(i => i.SessionId == sessionId).ToListAsync());
            Assert.Equal(2, items.Count);

            var session = await _factory.ExecuteDbAsync(db =>
                db.DisposalSessions.AsNoTracking().FirstAsync(s => s.SessionId == sessionId));
            Assert.True(session.WindowExpiresAt > DateTime.UtcNow.AddSeconds(45));
        }

        [Fact]
        public async Task IngestItemByBin_ResolvesLockedUserWithoutSessionId_ReturnsAngleAndRejectsAfterEnd()
        {
            using var userClient = _factory.CreateAuthorizedClient(_factory.Citizen1Id);
            var startResp = await userClient.PostAsJsonAsync(
                $"/api/v1/bins/{_factory.AvailableBinQr}/sessions",
                new { qrPayload = _factory.AvailableBinQr });
            Assert.Equal(HttpStatusCode.Created, startResp.StatusCode);

            using var startDoc = JsonDocument.Parse(await startResp.Content.ReadAsStringAsync());
            int sessionId = startDoc.RootElement.GetProperty("data").GetProperty("sessionId").GetInt32();

            using var deviceClient = _factory.CreateClient();
            deviceClient.DefaultRequestHeaders.Add("X-Device-Key", "device-secret");
            using var form = CreateImageForm("metal_can.jpg");

            var ingestResp = await deviceClient.PostAsync($"/api/v1/bins/{_factory.AvailableBinQr}/items", form);
            Assert.Equal(HttpStatusCode.Created, ingestResp.StatusCode);

            using var ingestDoc = JsonDocument.Parse(await ingestResp.Content.ReadAsStringAsync());
            var data = ingestDoc.RootElement.GetProperty("data");
            Assert.Equal(sessionId, data.GetProperty("sessionId").GetInt32());
            Assert.Equal(_factory.AvailableBinId, data.GetProperty("binId").GetInt32());
            Assert.Equal(_factory.Citizen1Id, data.GetProperty("userId").GetInt32());
            Assert.Equal("METAL", data.GetProperty("wasteType").GetString());
            Assert.Equal("metal", data.GetProperty("predictedLabel").GetString());
            Assert.Equal(72, data.GetProperty("angle").GetInt32());

            // End session -> bin lock releases and further hardware uploads fail with 409 NO_ACTIVE_SESSION
            var endResp = await userClient.PostAsync($"/api/v1/sessions/{sessionId}/end", null);
            Assert.Equal(HttpStatusCode.OK, endResp.StatusCode);

            using var formAfter = CreateImageForm("plastic.jpg");
            var rejectedResp = await deviceClient.PostAsync($"/api/v1/bins/{_factory.AvailableBinQr}/items", formAfter);
            Assert.Equal(HttpStatusCode.Conflict, rejectedResp.StatusCode);
            using var errDoc = JsonDocument.Parse(await rejectedResp.Content.ReadAsStringAsync());
            Assert.Equal("NO_ACTIVE_SESSION", errDoc.RootElement.GetProperty("error").GetProperty("code").GetString());
        }

        [Fact]
        public async Task MlNetClassificationAdapter_LoadsTrainedModelAndClassifiesValidJpeg()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["MLModel:ModelPath"] = Path.Combine(AppContext.BaseDirectory, "AI", "MLModel.mlnet")
                })
                .Build();

            var adapter = new MlNetClassificationAdapter(config, NullLogger<MlNetClassificationAdapter>.Instance);

            using var img = new Image<Rgb24>(64, 64, new Rgb24(220, 220, 220));
            using var jpegStream = new MemoryStream();
            await img.SaveAsJpegAsync(jpegStream);
            jpegStream.Position = 0;

            var formFile = new FormFile(jpegStream, 0, jpegStream.Length, "image", "sample.jpg")
            {
                Headers = new HeaderDictionary(),
                ContentType = "image/jpeg"
            };

            var result = await adapter.ClassifyImageAsync(formFile, jpegStream);

            Assert.Contains(result.WasteType, WasteTypeNames.All);
            Assert.Contains(result.PredictedLabel, new[] { "biological", "metal", "paper", "plastic", "trash" });
            Assert.Contains(result.Angle, new[] { 0, 72, 144, 216, 288 });
            Assert.True(result.ConfidenceScore > 0m && result.ConfidenceScore <= 1m);

            using var invalidStream = new MemoryStream(new byte[] { 1, 2, 3, 4 });
            var invalidFile = new FormFile(invalidStream, 0, invalidStream.Length, "image", "bad.jpg")
            {
                Headers = new HeaderDictionary(),
                ContentType = "image/jpeg"
            };

            var ex = await Assert.ThrowsAsync<ApiException>(() => adapter.ClassifyImageAsync(invalidFile, invalidStream));
            Assert.Equal(400, ex.StatusCode);
        }

        [Fact]
        public async Task IngestItems_ComputesPerTypeFillLevel_TriggersAlerts_AndResetsAfterService()
        {
            var unique = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
            int binId = await _factory.ExecuteDbAsync(async db =>
            {
                var bin = new SmartBin.Models.SmartBin
                {
                    SerialNumber = $"SN-CAP-{unique}",
                    QRCode = $"QR-CAP-{unique}",
                    Name = $"Capacity Test Bin {unique}",
                    Area = "Maadi",
                    District = "South",
                    Latitude = 29.9602m,
                    Longitude = 31.2569m,
                    Status = SmartBinStatus.Available,
                    FillLevel = 0m,
                    CollectorId = _factory.CollectorId,
                    LastHeartbeatAt = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow
                };
                db.SmartBins.Add(bin);
                await db.SaveChangesAsync();
                return bin.BinId;
            });

            int sessionId = await _factory.ExecuteDbAsync(async db =>
            {
                var session = new DisposalSession
                {
                    UserId = _factory.Citizen1Id,
                    BinId = binId,
                    StartTime = DateTime.UtcNow.AddSeconds(-5),
                    Status = SessionStatus.Active,
                    WindowExpiresAt = DateTime.UtcNow.AddMinutes(5),
                    PointsStatus = PointsStatus.Pending
                };
                db.DisposalSessions.Add(session);
                await db.SaveChangesAsync();
                return session.SessionId;
            });

            using var deviceClient = _factory.CreateClient();
            deviceClient.DefaultRequestHeaders.Add("X-Device-Key", "device-secret");

            async Task<JsonElement> DropItemAsync(string fileName, DateTime? capturedAt = null)
            {
                using var form = CreateImageForm(fileName, capturedAt);
                var resp = await deviceClient.PostAsync($"/api/v1/sessions/{sessionId}/items", form);
                Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
                var body = await resp.Content.ReadAsStringAsync();
                return JsonDocument.Parse(body).RootElement.GetProperty("data").Clone();
            }

            // 1 plastic item => 5%
            var first = await DropItemAsync("plastic.jpg");
            Assert.Equal(5m, first.GetProperty("binFillLevel").GetDecimal());
            Assert.Equal(SmartBinStatus.Available, first.GetProperty("binStatus").GetString());

            // Total 7 plastic items => 35% (7 / 20)
            JsonElement seventh = default;
            for (int i = 0; i < 6; i++)
            {
                seventh = await DropItemAsync("plastic.jpg");
            }
            Assert.Equal(35m, seventh.GetProperty("binFillLevel").GetDecimal());
            Assert.Equal(SmartBinStatus.Available, seventh.GetProperty("binStatus").GetString());

            // Add 2 metal items (10%) => overall bin fill stays at MAX compartment (35% plastic)
            JsonElement metalSecond = default;
            for (int i = 0; i < 2; i++)
            {
                metalSecond = await DropItemAsync("metal_can.jpg");
            }
            Assert.Equal(35m, metalSecond.GetProperty("binFillLevel").GetDecimal());
            Assert.Equal(SmartBinStatus.Available, metalSecond.GetProperty("binStatus").GetString());

            using var collectorClient = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var midDetailsResp = await collectorClient.GetAsync($"/api/v1/collector/bins/{binId}/details");
            Assert.Equal(HttpStatusCode.OK, midDetailsResp.StatusCode);

            using (var midDoc = JsonDocument.Parse(await midDetailsResp.Content.ReadAsStringAsync()))
            {
                var binData = midDoc.RootElement.GetProperty("data");
                Assert.Equal(35m, binData.GetProperty("fillLevel").GetDecimal());
                Assert.False(binData.GetProperty("closeToFillAlert").GetBoolean());
                Assert.False(binData.GetProperty("overflowAlert").GetBoolean());

                var compartments = binData.GetProperty("compartments").EnumerateArray().ToList();
                Assert.Equal(5, compartments.Count);

                var plastic = compartments.Single(c => c.GetProperty("wasteType").GetString() == WasteTypeNames.Plastic);
                Assert.Equal(7, plastic.GetProperty("itemCount").GetInt32());
                Assert.Equal(20, plastic.GetProperty("capacity").GetInt32());
                Assert.Equal(35m, plastic.GetProperty("fillLevel").GetDecimal());

                var metal = compartments.Single(c => c.GetProperty("wasteType").GetString() == WasteTypeNames.Metal);
                Assert.Equal(2, metal.GetProperty("itemCount").GetInt32());
                Assert.Equal(10m, metal.GetProperty("fillLevel").GetDecimal());

                var paper = compartments.Single(c => c.GetProperty("wasteType").GetString() == WasteTypeNames.Paper);
                Assert.Equal(0, paper.GetProperty("itemCount").GetInt32());
                Assert.Equal(0m, paper.GetProperty("fillLevel").GetDecimal());
            }

            // Reach 16 plastic items (80%) => FULL_80 + collector warning notification
            JsonElement sixteenth = default;
            for (int i = 0; i < 9; i++)
            {
                sixteenth = await DropItemAsync("plastic.jpg");
            }
            Assert.Equal(80m, sixteenth.GetProperty("binFillLevel").GetDecimal());
            Assert.Equal(SmartBinStatus.Full80, sixteenth.GetProperty("binStatus").GetString());

            // Reach 19 plastic items (95%) => NEEDS_SERVICE_95 + collector critical alert + admin overflow notification
            JsonElement nineteenth = default;
            for (int i = 0; i < 3; i++)
            {
                nineteenth = await DropItemAsync("plastic.jpg");
            }
            Assert.Equal(95m, nineteenth.GetProperty("binFillLevel").GetDecimal());
            Assert.Equal(SmartBinStatus.NeedsService95, nineteenth.GetProperty("binStatus").GetString());

            var collectorAlerts = await _factory.ExecuteDbAsync(db =>
                db.NotificationRecipients
                    .Include(nr => nr.Notification)
                    .Where(nr => nr.UserId == _factory.CollectorId && nr.Notification.ResourceId == binId.ToString())
                    .Select(nr => nr.Notification.Title)
                    .ToListAsync());
            Assert.Contains(collectorAlerts, t => t.Contains("Bin Nearly Full", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(collectorAlerts, t => t.Contains("Critical Fill Alert", StringComparison.OrdinalIgnoreCase));

            var adminOverflowAlerts = await _factory.ExecuteDbAsync(db =>
                db.Notifications
                    .Where(n => n.ResourceType == AdminNotificationSources.BinOverflow && n.ResourceId == binId.ToString())
                    .ToListAsync());
            Assert.NotEmpty(adminOverflowAlerts);

            // Service resets fill to 0% and clears compartment counts for future items
            var serviceResp = await collectorClient.PostAsync($"/api/v1/bins/{binId}/service", null);
            Assert.Equal(HttpStatusCode.OK, serviceResp.StatusCode);

            var afterServiceDetailsResp = await collectorClient.GetAsync($"/api/v1/collector/bins/{binId}/details");
            Assert.Equal(HttpStatusCode.OK, afterServiceDetailsResp.StatusCode);
            using (var resetDoc = JsonDocument.Parse(await afterServiceDetailsResp.Content.ReadAsStringAsync()))
            {
                var resetData = resetDoc.RootElement.GetProperty("data");
                Assert.Equal(0m, resetData.GetProperty("fillLevel").GetDecimal());
                Assert.Equal(SmartBinStatus.Available, resetData.GetProperty("status").GetString());
                Assert.All(resetData.GetProperty("compartments").EnumerateArray(),
                    c => Assert.Equal(0, c.GetProperty("itemCount").GetInt32()));
            }

            // Dropping 1 paper item after servicing gives 5% and leaves plastic at 0
            var postServiceDrop = await DropItemAsync("paper.jpg", DateTime.UtcNow.AddSeconds(2));
            Assert.Equal(5m, postServiceDrop.GetProperty("binFillLevel").GetDecimal());
            Assert.Equal(SmartBinStatus.Available, postServiceDrop.GetProperty("binStatus").GetString());

            var finalDetailsResp = await collectorClient.GetAsync($"/api/v1/collector/bins/{binId}/details");
            using var finalDoc = JsonDocument.Parse(await finalDetailsResp.Content.ReadAsStringAsync());
            var finalCompartments = finalDoc.RootElement.GetProperty("data").GetProperty("compartments").EnumerateArray().ToList();
            Assert.Equal(1, finalCompartments.Single(c => c.GetProperty("wasteType").GetString() == WasteTypeNames.Paper).GetProperty("itemCount").GetInt32());
            Assert.Equal(0, finalCompartments.Single(c => c.GetProperty("wasteType").GetString() == WasteTypeNames.Plastic).GetProperty("itemCount").GetInt32());
        }

        [Fact]
        public async Task RecordHeartbeat_RestoresOfflineBin_PreservesOrUpdatesFillLevel_AndRejectsCitizenJwt()
        {
            var unique = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
            string qrCode = $"QR-HB-{unique}";
            int binId = await _factory.ExecuteDbAsync(async db =>
            {
                var bin = new SmartBin.Models.SmartBin
                {
                    SerialNumber = $"SN-HB-{unique}",
                    QRCode = qrCode,
                    Name = $"Heartbeat Bin {unique}",
                    Area = "Zamalek",
                    District = "Central",
                    Latitude = 30.0609m,
                    Longitude = 31.2197m,
                    Status = SmartBinStatus.Offline,
                    FillLevel = 35m,
                    CollectorId = _factory.CollectorId,
                    LastHeartbeatAt = DateTime.UtcNow.AddMinutes(-15),
                    CreatedAt = DateTime.UtcNow
                };
                db.SmartBins.Add(bin);
                await db.SaveChangesAsync();
                return bin.BinId;
            });

            // Citizen JWT must be rejected
            using var citizenClient = _factory.CreateAuthorizedClient(_factory.Citizen1Id);
            var citizenResp = await citizenClient.PostAsync($"/api/v1/bins/{qrCode}/heartbeat", null);
            Assert.Equal(HttpStatusCode.Unauthorized, citizenResp.StatusCode);

            // Device heartbeat without fillLevel restores OFFLINE -> AVAILABLE while preserving 35% item-based fill
            using var deviceClient = _factory.CreateClient();
            deviceClient.DefaultRequestHeaders.Add("X-Device-Key", "device-secret");

            var keepaliveResp = await deviceClient.PostAsync($"/api/v1/bins/{qrCode}/heartbeat", null);
            Assert.Equal(HttpStatusCode.OK, keepaliveResp.StatusCode);
            using (var keepDoc = JsonDocument.Parse(await keepaliveResp.Content.ReadAsStringAsync()))
            {
                var data = keepDoc.RootElement.GetProperty("data");
                Assert.Equal(binId, data.GetProperty("binId").GetInt32());
                Assert.Equal(35m, data.GetProperty("fillLevel").GetDecimal());
                Assert.Equal(SmartBinStatus.Available, data.GetProperty("status").GetString());
            }

            // Heartbeat with sensor fillLevel=85 transitions to FULL_80 and notifies collector
            var thresholdResp = await deviceClient.PostAsJsonAsync($"/api/v1/bins/{binId}/heartbeat", new
            {
                fillLevel = 85m,
                capturedAt = DateTime.UtcNow
            });
            Assert.Equal(HttpStatusCode.OK, thresholdResp.StatusCode);
            using (var thrDoc = JsonDocument.Parse(await thresholdResp.Content.ReadAsStringAsync()))
            {
                var data = thrDoc.RootElement.GetProperty("data");
                Assert.Equal(85m, data.GetProperty("fillLevel").GetDecimal());
                Assert.Equal(SmartBinStatus.Full80, data.GetProperty("status").GetString());
            }

            var alerts = await _factory.ExecuteDbAsync(db =>
                db.NotificationRecipients
                    .Include(nr => nr.Notification)
                    .Where(nr => nr.UserId == _factory.CollectorId && nr.Notification.ResourceId == binId.ToString())
                    .Select(nr => nr.Notification.Title)
                    .ToListAsync());
            Assert.Contains(alerts, t => t.Contains("Bin Nearly Full", StringComparison.OrdinalIgnoreCase));

            var missingResp = await deviceClient.PostAsync("/api/v1/bins/99999999/heartbeat", null);
            Assert.Equal(HttpStatusCode.NotFound, missingResp.StatusCode);
        }

        private async Task<int> CreateSessionAsync(DateTime windowExpiresAt, string status = SessionStatus.Active)
        {
            return await _factory.ExecuteDbAsync(async db =>
            {
                var session = new DisposalSession
                {
                    UserId = _factory.Citizen1Id,
                    BinId = _factory.AvailableBinId,
                    StartTime = DateTime.UtcNow.AddSeconds(-10),
                    Status = status,
                    WindowExpiresAt = windowExpiresAt,
                    PointsStatus = PointsStatus.Pending
                };
                db.DisposalSessions.Add(session);
                await db.SaveChangesAsync();
                return session.SessionId;
            });
        }

        private static MultipartFormDataContent CreateImageForm(string fileName, DateTime? capturedAt = null)
        {
            var form = new MultipartFormDataContent();
            var bytes = new ByteArrayContent(new byte[] { 1, 2, 3, 4 });
            bytes.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
            form.Add(bytes, "image", fileName);
            form.Add(new StringContent((capturedAt ?? DateTime.UtcNow).ToString("O")), "capturedAt");
            return form;
        }
    }
}
