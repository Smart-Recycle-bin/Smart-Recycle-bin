using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SmartBin.Models;
using SmartBin.Models.Constants;
using SmartBin.Tests.Infrastructure;

namespace SmartBin.Tests
{
    public class CatalogAndVoucherTests : IAsyncLifetime
    {
        private readonly SmartBinTestFactory _factory = new();

        public Task InitializeAsync() => _factory.InitializeAsync();
        public Task DisposeAsync() => _factory.DisposeAsync();

        [Fact]
        public async Task BrowseCatalog_GroupsByCategory_FiltersAffordable_AndReturnsDetail()
        {
            int telecomCatId = 0;
            int cheapRewardId = 0;

            await _factory.ExecuteDbAsync(async db =>
            {
                var cat1 = new RewardCategory { Name = $"CatCheap_{Guid.NewGuid():N}", IsActive = true };
                var cat2 = new RewardCategory { Name = $"CatExpensive_{Guid.NewGuid():N}", IsActive = true };
                db.RewardCategories.AddRange(cat1, cat2);
                await db.SaveChangesAsync();

                telecomCatId = cat1.CategoryId;

                var r1 = new Reward { Name = "10 EGP Top-up", CategoryId = cat1.CategoryId, PointsCost = 100, StockQuantity = 5, IsActive = true };
                var r2 = new Reward { Name = "20 EGP Top-up", CategoryId = cat1.CategoryId, PointsCost = 200, StockQuantity = 3, IsActive = true };
                var r3 = new Reward { Name = "500 EGP Voucher", CategoryId = cat2.CategoryId, PointsCost = 5000, StockQuantity = 2, IsActive = true };
                db.Rewards.AddRange(r1, r2, r3);

                var wallet = await db.Wallets.FirstAsync(w => w.UserId == _factory.Citizen1Id);
                wallet.AvailablePoints = 150;
                await db.SaveChangesAsync();

                cheapRewardId = r1.RewardId;
            });

            using var client = _factory.CreateAuthorizedClient(_factory.Citizen1Id);

            var affordableResp = await client.GetAsync("/api/v1/catalog?affordableOnly=true&page=1&pageSize=10");
            Assert.Equal(HttpStatusCode.OK, affordableResp.StatusCode);

            using var doc = JsonDocument.Parse(await affordableResp.Content.ReadAsStringAsync());
            var data = doc.RootElement.GetProperty("data");
            Assert.Contains(data.EnumerateArray(), x => x.GetProperty("categoryId").GetInt32() == telecomCatId && x.GetProperty("optionsCount").GetInt32() == 2);
            Assert.DoesNotContain(data.EnumerateArray(), x => x.GetProperty("startingPointsCost").GetInt32() == 5000);

            var detailResp = await client.GetAsync($"/api/v1/catalog/{cheapRewardId}");
            Assert.Equal(HttpStatusCode.OK, detailResp.StatusCode);
            using var detailDoc = JsonDocument.Parse(await detailResp.Content.ReadAsStringAsync());
            Assert.Equal(2, detailDoc.RootElement.GetProperty("data").GetProperty("options").GetArrayLength());
        }

        [Fact]
        public async Task RedeemAndListVouchers_EnforcesSuspension_InsufficientPoints_AndStatusFilters()
        {
            int rewardId = 0;
            await _factory.ExecuteDbAsync(async db =>
            {
                var cat = new RewardCategory { Name = $"Retail_{Guid.NewGuid():N}", IsActive = true };
                db.RewardCategories.Add(cat);
                await db.SaveChangesAsync();

                var reward = new Reward { Name = "Retail 10 EGP", CategoryId = cat.CategoryId, PointsCost = 200, StockQuantity = 5, IsActive = true };
                db.Rewards.Add(reward);
                await db.SaveChangesAsync();

                var wallet = await db.Wallets.FirstAsync(w => w.UserId == _factory.Citizen1Id);
                wallet.AvailablePoints = 250;

                db.Vouchers.Add(new Voucher
                {
                    RedemptionId = 9001,
                    Code = "OLD-1111-2222",
                    UserId = _factory.Citizen1Id,
                    RewardId = reward.RewardId,
                    IssuedAt = DateTime.UtcNow.AddDays(-10),
                    RedeemedAt = DateTime.UtcNow.AddDays(-10),
                    ExpiryDate = DateTime.UtcNow.AddDays(-1),
                    Status = VoucherStatus.Unused,
                    PointsSpent = 50,
                    ValueEgpAtRedemption = 0.50m
                });

                await db.SaveChangesAsync();
                rewardId = reward.RewardId;
            });

            using var suspendedClient = _factory.CreateAuthorizedClient(_factory.SuspendedCitizenId);
            var suspendedResp = await suspendedClient.PostAsJsonAsync($"/api/v1/catalog/{rewardId}/redemptions", new { });
            Assert.Equal(HttpStatusCode.Forbidden, suspendedResp.StatusCode);

            using var client = _factory.CreateAuthorizedClient(_factory.Citizen1Id);
            var okResp = await client.PostAsJsonAsync($"/api/v1/catalog/{rewardId}/redemptions", new { });
            Assert.Equal(HttpStatusCode.Created, okResp.StatusCode);

            var insufficientResp = await client.PostAsJsonAsync($"/api/v1/catalog/{rewardId}/redemptions", new { });
            Assert.Equal(HttpStatusCode.Conflict, insufficientResp.StatusCode);

            var unusedResp = await client.GetAsync("/api/v1/vouchers?status=unused");
            Assert.Equal(HttpStatusCode.OK, unusedResp.StatusCode);
            using var unusedDoc = JsonDocument.Parse(await unusedResp.Content.ReadAsStringAsync());
            Assert.Equal(1, unusedDoc.RootElement.GetProperty("data").GetArrayLength());

            var expiredResp = await client.GetAsync("/api/v1/vouchers?status=expired");
            Assert.Equal(HttpStatusCode.OK, expiredResp.StatusCode);
            using var expiredDoc = JsonDocument.Parse(await expiredResp.Content.ReadAsStringAsync());
            Assert.Equal(1, expiredDoc.RootElement.GetProperty("data").GetArrayLength());
            Assert.Equal("expired", expiredDoc.RootElement.GetProperty("data")[0].GetProperty("status").GetString());
        }

        [Fact]
        public async Task GetFeaturedCatalog_ReturnsDbBackedActiveInStockRewards_NoHardcodedMocks()
        {
            int activeRewardId = 0;
            int outOfStockRewardId = 0;

            await _factory.ExecuteDbAsync(async db =>
            {
                var cat = new RewardCategory { Name = $"FeaturedCat_{Guid.NewGuid():N}", LogoUrl = "https://cdn.ecobin.local/cat.png", IsActive = true };
                db.RewardCategories.Add(cat);
                await db.SaveChangesAsync();

                var activeReward = new Reward
                {
                    Name = "DB Featured Reward",
                    Description = "Real DB reward item",
                    CategoryId = cat.CategoryId,
                    PointsCost = 300,
                    StockQuantity = 10,
                    IsActive = true,
                    ImageUrl = "https://cdn.ecobin.local/reward.png",
                    CreatedAt = DateTime.UtcNow.AddMinutes(5)
                };
                var outOfStock = new Reward
                {
                    Name = "DB Out Of Stock Reward",
                    CategoryId = cat.CategoryId,
                    PointsCost = 100,
                    StockQuantity = 0,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow.AddMinutes(10)
                };
                db.Rewards.AddRange(activeReward, outOfStock);
                await db.SaveChangesAsync();

                activeRewardId = activeReward.RewardId;
                outOfStockRewardId = outOfStock.RewardId;
            });

            using var client = _factory.CreateClient();
            var response = await client.GetAsync("/api/v1/catalog/featured");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var data = doc.RootElement.GetProperty("data");

            Assert.DoesNotContain(data.EnumerateArray(), x => x.GetProperty("bannerId").GetString() == "b1");
            Assert.DoesNotContain(data.EnumerateArray(), x => x.GetProperty("targetItemId").GetString() == outOfStockRewardId.ToString());
            Assert.Contains(data.EnumerateArray(), x =>
                x.GetProperty("bannerId").GetString() == $"reward-{activeRewardId}" &&
                x.GetProperty("title").GetString() == "DB Featured Reward" &&
                x.GetProperty("targetItemId").GetString() == activeRewardId.ToString());
        }

        [Fact]
        public async Task AdminCatalog_ReturnsCategoryLogoUrl_WithoutModifyingRewardImageUrl()
        {
            int catWithLogoId = 0;
            int catWithoutLogoId = 0;
            int rewardWithImageId = 0;
            int rewardNullImageId = 0;
            int rewardNoCatLogoId = 0;
            const string catLogo = "https://cdn.ecobin.local/categories/telecom.png";
            const string rewardImg = "https://cdn.ecobin.local/rewards/vodafone.png";

            await _factory.ExecuteDbAsync(async db =>
            {
                var catWithLogo = new RewardCategory
                {
                    Name = $"CatLogo_{Guid.NewGuid():N}",
                    LogoUrl = catLogo,
                    IsActive = true
                };
                var catWithoutLogo = new RewardCategory
                {
                    Name = $"CatNoLogo_{Guid.NewGuid():N}",
                    LogoUrl = null,
                    IsActive = true
                };
                db.RewardCategories.AddRange(catWithLogo, catWithoutLogo);
                await db.SaveChangesAsync();

                catWithLogoId = catWithLogo.CategoryId;
                catWithoutLogoId = catWithoutLogo.CategoryId;

                var rWithImage = new Reward
                {
                    Name = $"WithImage_{Guid.NewGuid():N}",
                    CategoryId = catWithLogoId,
                    PointsCost = 500,
                    StockQuantity = 10,
                    ImageUrl = rewardImg,
                    IsActive = true
                };
                var rNullImage = new Reward
                {
                    Name = $"NullImage_{Guid.NewGuid():N}",
                    CategoryId = catWithLogoId,
                    PointsCost = 400,
                    StockQuantity = 10,
                    ImageUrl = null,
                    IsActive = true
                };
                var rNoCatLogo = new Reward
                {
                    Name = $"NoCatLogo_{Guid.NewGuid():N}",
                    CategoryId = catWithoutLogoId,
                    PointsCost = 300,
                    StockQuantity = 10,
                    ImageUrl = "   ",
                    IsActive = true
                };
                db.Rewards.AddRange(rWithImage, rNullImage, rNoCatLogo);
                await db.SaveChangesAsync();

                rewardWithImageId = rWithImage.RewardId;
                rewardNullImageId = rNullImage.RewardId;
                rewardNoCatLogoId = rNoCatLogo.RewardId;
            });

            using var adminClient = _factory.CreateAuthorizedClient(_factory.AdminId, RoleNames.Admin);

            var listResp = await adminClient.GetAsync($"/api/v1/admin/catalog?categoryId={catWithLogoId}&page=1&pageSize=20");
            Assert.Equal(HttpStatusCode.OK, listResp.StatusCode);

            using var listDoc = JsonDocument.Parse(await listResp.Content.ReadAsStringAsync());
            var listData = listDoc.RootElement.GetProperty("data").EnumerateArray().ToList();

            var withImageDto = listData.Single(x => x.GetProperty("itemId").GetInt32() == rewardWithImageId);
            Assert.Equal(rewardImg, withImageDto.GetProperty("imageUrl").GetString());
            Assert.Equal(catLogo, withImageDto.GetProperty("categoryLogoUrl").GetString());

            var nullImageDto = listData.Single(x => x.GetProperty("itemId").GetInt32() == rewardNullImageId);
            Assert.Equal(JsonValueKind.Null, nullImageDto.GetProperty("imageUrl").ValueKind);
            Assert.Equal(catLogo, nullImageDto.GetProperty("categoryLogoUrl").GetString());

            var noLogoListResp = await adminClient.GetAsync($"/api/v1/admin/catalog?categoryId={catWithoutLogoId}&page=1&pageSize=20");
            Assert.Equal(HttpStatusCode.OK, noLogoListResp.StatusCode);
            using var noLogoDoc = JsonDocument.Parse(await noLogoListResp.Content.ReadAsStringAsync());
            var noCatLogoDto = noLogoDoc.RootElement.GetProperty("data").EnumerateArray().Single(x => x.GetProperty("itemId").GetInt32() == rewardNoCatLogoId);
            Assert.Equal(JsonValueKind.Null, noCatLogoDto.GetProperty("imageUrl").ValueKind);
            Assert.Equal(JsonValueKind.Null, noCatLogoDto.GetProperty("categoryLogoUrl").ValueKind);

            // Create reward without image -> returns categoryLogoUrl without persisting it as reward ImageUrl
            var createResp = await adminClient.PostAsJsonAsync("/api/v1/admin/catalog", new
            {
                title = $"CreatedNoImg_{Guid.NewGuid():N}",
                categoryId = catWithLogoId,
                voucherCodeType = "code",
                pointsCost = 250,
                stock = 5
            });
            Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
            using var createDoc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
            var createdData = createDoc.RootElement.GetProperty("data");
            var createdId = createdData.GetProperty("itemId").GetInt32();
            Assert.Equal(JsonValueKind.Null, createdData.GetProperty("imageUrl").ValueKind);
            Assert.Equal(catLogo, createdData.GetProperty("categoryLogoUrl").GetString());

            // Verify PUT updates and still preserves categoryLogoUrl
            var updateResp = await adminClient.PutAsJsonAsync($"/api/v1/admin/catalog/{createdId}", new
            {
                pointsCost = 300
            });
            Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
            using var updateDoc = JsonDocument.Parse(await updateResp.Content.ReadAsStringAsync());
            var updatedData = updateDoc.RootElement.GetProperty("data");
            Assert.Equal(JsonValueKind.Null, updatedData.GetProperty("imageUrl").ValueKind);
            Assert.Equal(catLogo, updatedData.GetProperty("categoryLogoUrl").GetString());

            // Confirm database Reward.ImageUrl remains null
            await _factory.ExecuteDbAsync(async db =>
            {
                var dbReward = await db.Rewards.FirstAsync(r => r.RewardId == createdId);
                Assert.Null(dbReward.ImageUrl);
            });
        }
    }
}