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
    /// Collector &amp; fleet operations: E62 (service bin).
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
        // Helpers
        // ---------------------------------------------------------------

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
