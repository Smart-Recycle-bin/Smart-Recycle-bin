using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartBin.Models;
using SmartBin.Models.Constants;
using SmartBin.Tests.Infrastructure;

namespace SmartBin.Tests
{
    /// <summary>
    /// Collector &amp; fleet operations: E62 (service bin), E63-A (my bins), E63-B (my bin details).
    /// </summary>
    public class CollectorBinsTests : IAsyncLifetime
    {
        private readonly SmartBinTestFactory _factory = new();

        private int _otherCollectorId;

        public async Task InitializeAsync()
        {
            await _factory.InitializeAsync();
            _otherCollectorId = await CreateCollectorAsync("collector2@test.local", "Collector Two");
        }

        public Task DisposeAsync() => _factory.DisposeAsync();

        // ---------------------------------------------------------------
        // E62 — POST /api/v1/bins/{binId}/service
        // ---------------------------------------------------------------

        [Fact]
        public async Task ServiceBin_AssignedCollector_ResetsBinAndCreatesServiceRecord()
        {
            var binId = _factory.Full80BinId; // seeded FULL_80 with FillLevel 82
            await AssignBinAsync(binId, _factory.CollectorId);

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var before = DateTime.UtcNow;

            var response = await client.PostAsync($"/api/v1/bins/{binId}/service", null);
            var after = DateTime.UtcNow;

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = doc.RootElement;
            Assert.True(root.GetProperty("success").GetBoolean());

            var data = root.GetProperty("data");
            Assert.Equal(binId, data.GetProperty("binId").GetInt32());
            Assert.Equal(SmartBinStatus.Available, data.GetProperty("status").GetString());
            Assert.Equal(0m, data.GetProperty("fillLevel").GetDecimal());
            var servicedAt = data.GetProperty("servicedAt").GetDateTime().ToUniversalTime();
            Assert.InRange(servicedAt, before.AddSeconds(-1), after.AddSeconds(1));

            var bin = await _factory.ExecuteDbAsync(db =>
                db.SmartBins.AsNoTracking().SingleAsync(b => b.BinId == binId));
            Assert.Equal(0m, bin.FillLevel);
            Assert.Equal(SmartBinStatus.Available, bin.Status);
            Assert.Equal(_factory.CollectorId, bin.CollectorId);

            var records = await _factory.ExecuteDbAsync(db =>
                db.ServiceRecords.AsNoTracking().Where(sr => sr.BinId == binId).ToListAsync());
            var record = Assert.Single(records);
            Assert.Equal(_factory.CollectorId, record.CollectorId);
            Assert.Equal(82m, record.PreviousFillLevel);
        }

        [Fact]
        public async Task ServiceBin_DifferentCollector_Returns403AndChangesNothing()
        {
            var binId = _factory.Full80BinId;
            await AssignBinAsync(binId, _otherCollectorId);

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.PostAsync($"/api/v1/bins/{binId}/service", null);

            await AssertErrorAsync(response, HttpStatusCode.Forbidden, "FORBIDDEN");
            await AssertBinUntouchedAsync(binId, 82m, SmartBinStatus.Full80);
        }

        [Fact]
        public async Task ServiceBin_UnassignedBin_Returns403AndChangesNothing()
        {
            var binId = _factory.Full80BinId; // CollectorId is null in the seed

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.PostAsync($"/api/v1/bins/{binId}/service", null);

            await AssertErrorAsync(response, HttpStatusCode.Forbidden, "FORBIDDEN");
            await AssertBinUntouchedAsync(binId, 82m, SmartBinStatus.Full80);
        }

        [Fact]
        public async Task ServiceBin_NonExistentBin_Returns404()
        {
            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.PostAsync("/api/v1/bins/999999/service", null);

            await AssertErrorAsync(response, HttpStatusCode.NotFound, "NOT_FOUND");
        }

        [Fact]
        public async Task ServiceBin_InvalidBinId_Returns400()
        {
            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.PostAsync("/api/v1/bins/0/service", null);

            await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        }

        [Fact]
        public async Task ServiceBin_NoToken_Returns401()
        {
            using var client = _factory.CreateClient();
            var response = await client.PostAsync($"/api/v1/bins/{_factory.Full80BinId}/service", null);

            await AssertErrorAsync(response, HttpStatusCode.Unauthorized, "UNAUTHORIZED");
        }

        [Theory]
        [InlineData("USER_CITIZEN")]
        [InlineData("SYS_ADMIN")]
        public async Task ServiceBin_NonCollectorRole_Returns403(string role)
        {
            var binId = _factory.Full80BinId;
            await AssignBinAsync(binId, _factory.CollectorId);

            // Even a token whose user id matches the assigned collector is rejected without the role.
            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, role);
            var response = await client.PostAsync($"/api/v1/bins/{binId}/service", null);

            await AssertErrorAsync(response, HttpStatusCode.Forbidden, "FORBIDDEN");
            await AssertBinUntouchedAsync(binId, 82m, SmartBinStatus.Full80);
        }

        // ---------------------------------------------------------------
        // E63-A — GET /api/v1/collector/bins
        // ---------------------------------------------------------------

        [Fact]
        public async Task GetMyBins_ReturnsOnlyCallersBins_OrderedByFillLevelDesc()
        {
            // Seed: Available(10), Full80(82), NeedsService95(96), Offline(20)
            await AssignBinAsync(_factory.AvailableBinId, _factory.CollectorId);
            await AssignBinAsync(_factory.Full80BinId, _factory.CollectorId);
            await AssignBinAsync(_factory.NeedsServiceBinId, _otherCollectorId);
            // OfflineBinId stays unassigned.

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync("/api/v1/collector/bins");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = doc.RootElement;
            Assert.True(root.GetProperty("success").GetBoolean());

            var items = root.GetProperty("data").EnumerateArray().ToList();
            Assert.Equal(
                new[] { _factory.Full80BinId, _factory.AvailableBinId },
                items.Select(i => i.GetProperty("binId").GetInt32()).ToArray());
        }

        [Fact]
        public async Task GetMyBins_ItemHasExactlyTheFourContractFields()
        {
            await AssignBinAsync(_factory.Full80BinId, _factory.CollectorId);

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync("/api/v1/collector/bins");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var item = Assert.Single(doc.RootElement.GetProperty("data").EnumerateArray().ToList());

            Assert.Equal(
                new[] { "binId", "fillLevel", "overflowAlert", "status" },
                item.EnumerateObject().Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());

            Assert.Equal(_factory.Full80BinId, item.GetProperty("binId").GetInt32());
            Assert.Equal(SmartBinStatus.Full80, item.GetProperty("status").GetString());
            Assert.Equal(82m, item.GetProperty("fillLevel").GetDecimal());
            Assert.False(item.GetProperty("overflowAlert").GetBoolean());
        }

        [Theory]
        [InlineData("95", SmartBinStatus.Available, true)]
        [InlineData("82", SmartBinStatus.Available, false)]
        [InlineData("96", SmartBinStatus.Offline, true)]
        [InlineData("70", SmartBinStatus.NeedsService95, true)]
        [InlineData("94.99", SmartBinStatus.Full80, false)]
        public async Task GetMyBins_OverflowAlert_IsFillAtLeast95OrNeedsService95(
            string fillLevel, string status, bool expectedAlert)
        {
            var binId = _factory.AvailableBinId;
            await SetBinStateAsync(binId, decimal.Parse(fillLevel, System.Globalization.CultureInfo.InvariantCulture), status);
            await AssignBinAsync(binId, _factory.CollectorId);

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync("/api/v1/collector/bins");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var item = Assert.Single(doc.RootElement.GetProperty("data").EnumerateArray().ToList());
            Assert.Equal(status, item.GetProperty("status").GetString());
            Assert.Equal(expectedAlert, item.GetProperty("overflowAlert").GetBoolean());
        }

        [Fact]
        public async Task GetMyBins_NoAssignedBins_ReturnsEmptyArray()
        {
            await AssignBinAsync(_factory.Full80BinId, _otherCollectorId);

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync("/api/v1/collector/bins");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var data = doc.RootElement.GetProperty("data");
            Assert.Equal(JsonValueKind.Array, data.ValueKind);
            Assert.Equal(0, data.GetArrayLength());
        }

        [Fact]
        public async Task GetMyBins_CollectorIdQueryParameter_IsIgnored()
        {
            await AssignBinAsync(_factory.Full80BinId, _otherCollectorId);

            // Attempt to read another collector's bins by passing their id: must have no effect.
            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync($"/api/v1/collector/bins?collectorId={_otherCollectorId}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(0, doc.RootElement.GetProperty("data").GetArrayLength());
        }

        [Fact]
        public async Task GetMyBins_MoreThan500Assigned_ReturnsTop500ByFillLevel()
        {
            const int cap = 500;

            // One low-fill bin (inserted first => lowest BinId) plus 500 higher-fill bins.
            // Ordered by FillLevel DESC, the low-fill bin is #501 and must be cut by the limit.
            var lowFillBinId = await _factory.ExecuteDbAsync(async db =>
            {
                var lowFill = new SmartBin.Models.SmartBin
                {
                    SerialNumber = "CAP-LOW",
                    QRCode = "QR-CAP-LOW",
                    Status = SmartBinStatus.Available,
                    FillLevel = 1,
                    CollectorId = _factory.CollectorId
                };
                db.SmartBins.Add(lowFill);
                await db.SaveChangesAsync();

                db.SmartBins.AddRange(Enumerable.Range(1, cap).Select(i => new SmartBin.Models.SmartBin
                {
                    SerialNumber = $"CAP-{i:D4}",
                    QRCode = $"QR-CAP-{i:D4}",
                    Status = SmartBinStatus.Available,
                    FillLevel = 10 + (i % 80),
                    CollectorId = _factory.CollectorId
                }));
                await db.SaveChangesAsync();

                return lowFill.BinId;
            });

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync("/api/v1/collector/bins");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var items = doc.RootElement.GetProperty("data").EnumerateArray()
                .Select(i => (BinId: i.GetProperty("binId").GetInt32(), Fill: i.GetProperty("fillLevel").GetDecimal()))
                .ToList();

            Assert.Equal(cap, items.Count);
            Assert.DoesNotContain(items, i => i.BinId == lowFillBinId);

            // Order is FillLevel DESC, then BinId ASC.
            var expectedOrder = items.OrderByDescending(i => i.Fill).ThenBy(i => i.BinId).ToList();
            Assert.Equal(expectedOrder, items);
        }

        [Fact]
        public async Task GetMyBins_NoToken_Returns401()
        {
            using var client = _factory.CreateClient();
            var response = await client.GetAsync("/api/v1/collector/bins");

            await AssertErrorAsync(response, HttpStatusCode.Unauthorized, "UNAUTHORIZED");
        }

        [Fact]
        public async Task GetMyBins_InvalidToken_Returns401()
        {
            using var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "not-a-valid-jwt");
            var response = await client.GetAsync("/api/v1/collector/bins");

            await AssertErrorAsync(response, HttpStatusCode.Unauthorized, "UNAUTHORIZED");
        }

        [Theory]
        [InlineData("USER_CITIZEN")]
        [InlineData("SYS_ADMIN")]
        public async Task GetMyBins_NonCollectorRole_Returns403(string role)
        {
            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, role);
            var response = await client.GetAsync("/api/v1/collector/bins");

            await AssertErrorAsync(response, HttpStatusCode.Forbidden, "FORBIDDEN");
        }

        // ---------------------------------------------------------------
        // E63-B — GET /api/v1/collector/bins/{binId}
        // ---------------------------------------------------------------

        [Fact]
        public async Task GetMyBinDetails_AssignedBin_ReturnsExactlyTheSevenContractFields()
        {
            var binId = _factory.Full80BinId; // seeded FULL_80 with FillLevel 82
            await SetBinLocationAsync(binId, 30.0444m, 31.2357m);
            await AssignBinAsync(binId, _factory.CollectorId);

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync($"/api/v1/collector/bins/{binId}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = doc.RootElement;
            Assert.True(root.GetProperty("success").GetBoolean());

            var data = root.GetProperty("data");
            Assert.Equal(
                new[] { "binId", "fillLevel", "latitude", "longitude", "overflowAlert", "predictedFullAt", "status" },
                data.EnumerateObject().Select(p => p.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray());

            Assert.Equal(binId, data.GetProperty("binId").GetInt32());
            Assert.Equal(30.0444m, data.GetProperty("latitude").GetDecimal());
            Assert.Equal(31.2357m, data.GetProperty("longitude").GetDecimal());
            Assert.Equal(SmartBinStatus.Full80, data.GetProperty("status").GetString());
            Assert.Equal(82m, data.GetProperty("fillLevel").GetDecimal());
            Assert.False(data.GetProperty("overflowAlert").GetBoolean());

            // No historical fill-rate telemetry or prediction model exists; contract returns null until real data exists.
            Assert.Equal(JsonValueKind.Null, data.GetProperty("predictedFullAt").ValueKind);
        }

        [Fact]
        public async Task GetMyBinDetails_NeedsService95Bin_HasOverflowAlert()
        {
            var binId = _factory.NeedsServiceBinId; // seeded NEEDS_SERVICE_95 with FillLevel 96
            await AssignBinAsync(binId, _factory.CollectorId);

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync($"/api/v1/collector/bins/{binId}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var data = doc.RootElement.GetProperty("data");
            Assert.Equal(SmartBinStatus.NeedsService95, data.GetProperty("status").GetString());
            Assert.True(data.GetProperty("overflowAlert").GetBoolean());
        }

        [Fact]
        public async Task GetMyBinDetails_BinWithoutCoordinates_ReturnsNullLatLng()
        {
            var binId = _factory.Full80BinId;
            await SetBinLocationAsync(binId, null, null);
            await AssignBinAsync(binId, _factory.CollectorId);

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync($"/api/v1/collector/bins/{binId}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var data = doc.RootElement.GetProperty("data");
            Assert.Equal(JsonValueKind.Null, data.GetProperty("latitude").ValueKind);
            Assert.Equal(JsonValueKind.Null, data.GetProperty("longitude").ValueKind);
        }

        [Fact]
        public async Task GetMyBinDetails_BinAssignedToAnotherCollector_Returns404()
        {
            var binId = _factory.Full80BinId;
            await AssignBinAsync(binId, _otherCollectorId);

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync($"/api/v1/collector/bins/{binId}");

            await AssertErrorAsync(response, HttpStatusCode.NotFound, "BIN_NOT_FOUND");
        }

        [Fact]
        public async Task GetMyBinDetails_UnassignedBin_Returns404()
        {
            var binId = _factory.Full80BinId; // CollectorId is null in the seed

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync($"/api/v1/collector/bins/{binId}");

            await AssertErrorAsync(response, HttpStatusCode.NotFound, "BIN_NOT_FOUND");
        }

        [Fact]
        public async Task GetMyBinDetails_NonExistentBin_Returns404()
        {
            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync("/api/v1/collector/bins/999999");

            await AssertErrorAsync(response, HttpStatusCode.NotFound, "BIN_NOT_FOUND");
        }

        [Fact]
        public async Task GetMyBinDetails_CollectorIdQueryParameter_IsIgnored()
        {
            var binId = _factory.Full80BinId;
            await AssignBinAsync(binId, _otherCollectorId);

            // Passing the owner's id must not grant access: identity comes from the JWT only.
            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync($"/api/v1/collector/bins/{binId}?collectorId={_otherCollectorId}");

            await AssertErrorAsync(response, HttpStatusCode.NotFound, "BIN_NOT_FOUND");
        }

        [Fact]
        public async Task GetMyBinDetails_InvalidBinId_Returns400()
        {
            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync("/api/v1/collector/bins/0");

            await AssertErrorAsync(response, HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        }

        [Fact]
        public async Task GetMyBinDetails_NoToken_Returns401()
        {
            using var client = _factory.CreateClient();
            var response = await client.GetAsync($"/api/v1/collector/bins/{_factory.Full80BinId}");

            await AssertErrorAsync(response, HttpStatusCode.Unauthorized, "UNAUTHORIZED");
        }

        [Theory]
        [InlineData("USER_CITIZEN")]
        [InlineData("SYS_ADMIN")]
        public async Task GetMyBinDetails_NonCollectorRole_Returns403(string role)
        {
            var binId = _factory.Full80BinId;
            await AssignBinAsync(binId, _factory.CollectorId);

            // Even a token whose user id matches the assigned collector is rejected without the role.
            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, role);
            var response = await client.GetAsync($"/api/v1/collector/bins/{binId}");

            await AssertErrorAsync(response, HttpStatusCode.Forbidden, "FORBIDDEN");
        }

        // ---------------------------------------------------------------
        // Extended Collector Mobile Endpoints — /assigned, /{binId}/details,
        // assignment notifications & POST /api/v1/notifications/mark-all-read
        // ---------------------------------------------------------------

        [Fact]
        public async Task GetAssignedBinsDetailed_ReturnsRichMetadataAndCloseToFillAlert()
        {
            var binId = _factory.Full80BinId; // FillLevel 82, FULL_80
            await SetBinLocationAsync(binId, 30.0444m, 31.2357m);
            await AssignBinAsync(binId, _factory.CollectorId);

            await _factory.ExecuteDbAsync(async db =>
            {
                var bin = await db.SmartBins.SingleAsync(b => b.BinId == binId);
                bin.Name = "Maadi Hub";
                bin.Area = "Degla";
                db.ServiceRecords.Add(new ServiceRecord
                {
                    BinId = binId,
                    CollectorId = _factory.CollectorId,
                    ServicedAt = DateTime.UtcNow.AddHours(-6),
                    PreviousFillLevel = 95m
                });
                await db.SaveChangesAsync();
            });

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var listResponse = await client.GetAsync("/api/v1/collector/bins/assigned");
            Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

            using var listDoc = JsonDocument.Parse(await listResponse.Content.ReadAsStringAsync());
            var item = Assert.Single(listDoc.RootElement.GetProperty("data").EnumerateArray().ToList());
            Assert.Equal(binId, item.GetProperty("binId").GetInt32());
            Assert.Equal("Maadi Hub", item.GetProperty("name").GetString());
            Assert.Equal("Degla", item.GetProperty("area").GetString());
            Assert.Equal("Maadi", item.GetProperty("district").GetString());
            Assert.Equal(30.0444m, item.GetProperty("latitude").GetDecimal());
            Assert.Equal(31.2357m, item.GetProperty("longitude").GetDecimal());
            Assert.True(item.GetProperty("closeToFillAlert").GetBoolean());
            Assert.False(item.GetProperty("overflowAlert").GetBoolean());
            Assert.NotEqual(JsonValueKind.Null, item.GetProperty("lastServicedAt").ValueKind);

            var detailsResponse = await client.GetAsync($"/api/v1/collector/bins/{binId}/details");
            Assert.Equal(HttpStatusCode.OK, detailsResponse.StatusCode);
            using var detailsDoc = JsonDocument.Parse(await detailsResponse.Content.ReadAsStringAsync());
            Assert.Equal("Maadi Hub", detailsDoc.RootElement.GetProperty("data").GetProperty("name").GetString());
        }

        [Fact]
        public async Task GetAssignedBinDetailed_DifferentCollector_Returns404()
        {
            var binId = _factory.Full80BinId;
            await AssignBinAsync(binId, _otherCollectorId);

            using var client = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var response = await client.GetAsync($"/api/v1/collector/bins/{binId}/details");

            await AssertErrorAsync(response, HttpStatusCode.NotFound, "BIN_NOT_FOUND");
        }

        [Fact]
        public async Task AssignCollector_CreatesCollectorNotification_AndMarkAllReadClearsUnread()
        {
            using var adminClient = _factory.CreateAuthorizedClient(_factory.AdminId, "SYS_ADMIN");
            var assignPayload = new StringContent(
                JsonSerializer.Serialize(new { collectorId = _factory.CollectorId }),
                System.Text.Encoding.UTF8,
                "application/json");
            var assignResponse = await adminClient.PostAsync(
                $"/api/v1/admin/bins/{_factory.Full80BinId}/assignment",
                assignPayload);
            Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);

            using var collectorClient = _factory.CreateAuthorizedClient(_factory.CollectorId, "OPS_COLLECTOR");
            var unreadResponse = await collectorClient.GetAsync("/api/v1/notifications/unread-count");
            Assert.Equal(HttpStatusCode.OK, unreadResponse.StatusCode);
            using var unreadDoc = JsonDocument.Parse(await unreadResponse.Content.ReadAsStringAsync());
            Assert.True(unreadDoc.RootElement.GetProperty("data").GetProperty("unreadCount").GetInt32() >= 1);

            var markAllResponse = await collectorClient.PostAsync("/api/v1/notifications/mark-all-read", null);
            Assert.Equal(HttpStatusCode.OK, markAllResponse.StatusCode);
            using var markAllDoc = JsonDocument.Parse(await markAllResponse.Content.ReadAsStringAsync());
            Assert.Equal(0, markAllDoc.RootElement.GetProperty("data").GetProperty("unreadCount").GetInt32());
        }

        // ---------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------

        private Task SetBinLocationAsync(int binId, decimal? latitude, decimal? longitude)
        {
            return _factory.ExecuteDbAsync(async db =>
            {
                var bin = await db.SmartBins.SingleAsync(b => b.BinId == binId);
                bin.Latitude = latitude;
                bin.Longitude = longitude;
                await db.SaveChangesAsync();
            });
        }

        private Task SetBinStateAsync(int binId, decimal fillLevel, string status)
        {
            return _factory.ExecuteDbAsync(async db =>
            {
                var bin = await db.SmartBins.SingleAsync(b => b.BinId == binId);
                bin.FillLevel = fillLevel;
                bin.Status = status;
                await db.SaveChangesAsync();
            });
        }

        private async Task<int> CreateCollectorAsync(string email, string displayName)
        {
            using var scope = _factory.Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                DisplayName = displayName,
                EmailConfirmed = true,
                AccountStatus = "active",
                CreatedAt = DateTime.UtcNow,
                LastActiveAt = DateTime.UtcNow
            };

            var created = await userManager.CreateAsync(user, "Test@12345!");
            Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(e => e.Description)));

            var roleAdded = await userManager.AddToRoleAsync(user, "OPS_COLLECTOR");
            Assert.True(roleAdded.Succeeded, string.Join(", ", roleAdded.Errors.Select(e => e.Description)));

            return user.Id;
        }

        private Task AssignBinAsync(int binId, int? collectorId)
        {
            return _factory.ExecuteDbAsync(async db =>
            {
                var bin = await db.SmartBins.SingleAsync(b => b.BinId == binId);
                bin.CollectorId = collectorId;
                bin.AssignedAt = collectorId.HasValue ? DateTime.UtcNow : null;
                await db.SaveChangesAsync();
            });
        }

        [Fact]
        public async Task Perf01AndLedgerContract_SpatialSearchLeaderboardBadgesAndLedgerSources_Succeed()
        {
            await SetBinLocationAsync(_factory.Full80BinId, 30.0444m, 31.2357m);

            using var citizenClient = _factory.CreateAuthorizedClient(_factory.Citizen1Id, "USER_CITIZEN");
            using var adminClient = _factory.CreateAuthorizedClient(_factory.AdminId, "SYS_ADMIN");

            var nearbyResp = await citizenClient.GetAsync("/api/v1/bins?lat=30.0444&lng=31.2357&radiusKm=5");
            Assert.Equal(HttpStatusCode.OK, nearbyResp.StatusCode);

            var searchGeoResp = await citizenClient.GetAsync($"/api/v1/bins/search?query={_factory.Full80BinId}&lat=30.0444&lng=31.2357");
            Assert.Equal(HttpStatusCode.OK, searchGeoResp.StatusCode);
            using (var searchDoc = JsonDocument.Parse(await searchGeoResp.Content.ReadAsStringAsync()))
            {
                Assert.Contains(searchDoc.RootElement.GetProperty("data").EnumerateArray(),
                    b => b.GetProperty("binId").GetInt32() == _factory.Full80BinId);
            }

            var searchNoGeoResp = await citizenClient.GetAsync($"/api/v1/bins/search?query={_factory.Full80BinId}");
            Assert.Equal(HttpStatusCode.OK, searchNoGeoResp.StatusCode);

            var leaderboardResp = await adminClient.GetAsync("/api/v1/leaderboard?scope=all-time&sortBy=displayName&sortDir=asc");
            Assert.Equal(HttpStatusCode.OK, leaderboardResp.StatusCode);

            var badgesResp = await adminClient.GetAsync("/api/v1/admin/badges");
            Assert.Equal(HttpStatusCode.OK, badgesResp.StatusCode);

            var ledgerCanonicalResp = await adminClient.GetAsync("/api/v1/admin/ledger?source=session_award");
            Assert.Equal(HttpStatusCode.OK, ledgerCanonicalResp.StatusCode);

            var ledgerAliasResp = await adminClient.GetAsync("/api/v1/admin/ledger?source=session_confirm");
            Assert.Equal(HttpStatusCode.OK, ledgerAliasResp.StatusCode);
        }

        private async Task AssertBinUntouchedAsync(int binId, decimal expectedFill, string expectedStatus)
        {
            var bin = await _factory.ExecuteDbAsync(db =>
                db.SmartBins.AsNoTracking().SingleAsync(b => b.BinId == binId));
            Assert.Equal(expectedFill, bin.FillLevel);
            Assert.Equal(expectedStatus, bin.Status);

            var recordCount = await _factory.ExecuteDbAsync(db =>
                db.ServiceRecords.CountAsync(sr => sr.BinId == binId));
            Assert.Equal(0, recordCount);
        }

        private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode expectedStatus, string expectedCode)
        {
            Assert.Equal(expectedStatus, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = doc.RootElement;
            Assert.False(root.GetProperty("success").GetBoolean());
            Assert.Equal(expectedCode, root.GetProperty("error").GetProperty("code").GetString());
        }
    }
}
