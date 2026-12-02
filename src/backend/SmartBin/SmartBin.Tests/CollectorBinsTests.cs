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
    /// Collector &amp; fleet operations: E62 (service bin), E63-A (my bins).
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
        // Helpers
        // ---------------------------------------------------------------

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
