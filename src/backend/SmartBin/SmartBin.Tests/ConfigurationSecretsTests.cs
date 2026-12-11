using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using SmartBin.Common;
using SmartBin.Models;
using SmartBin.Services.Auth;

namespace SmartBin.Tests
{
    public class ConfigurationSecretsTests
    {
        private sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
        {
            public string EnvironmentName { get; set; } = environmentName;
            public string ApplicationName { get; set; } = "SmartBin";
            public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
            public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        }

        [Fact]
        public void AddEnvironmentMappings_ResolvesAllExistingConfigurationPathsAndServices()
        {
            var env = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["DATABASE_CONNECTION_STRING"] = "Server=localhost;Database=TestEnvDb;Trusted_Connection=True;",
                ["JWT_SECRET"] = "test_jwt_signing_key_with_at_least_32_characters!",
                ["OTP_HASH_KEY"] = "test_otp_hash_key_with_at_least_32_characters!",
                ["SMTP_HOST"] = "smtp.test.local",
                ["SMTP_PORT"] = "2525",
                ["SMTP_SENDER_EMAIL"] = "noreply@test.local",
                ["SMTP_PASSWORD"] = "test-smtp-password-placeholder",
                ["CLOUDFLARE_R2_ACCOUNT_ID"] = "acc1234567890",
                ["CLOUDFLARE_R2_ACCESS_KEY_ID"] = "12345678901234567890123456789012",
                ["CLOUDFLARE_R2_SECRET_ACCESS_KEY"] = "test-r2-secret",
                ["CLOUDFLARE_R2_BUCKET_NAME"] = "ecobin-test",
                ["CLOUDFLARE_R2_PUBLIC_BASE_URL"] = "https://cdn.test.local",
                ["FIREBASE_SERVICE_ACCOUNT_PATH"] = @"C:\temp\firebase-test.json",
                ["DEVICE_INGESTION_API_KEY"] = "device-api-key-test",
                ["CORS_ALLOWED_ORIGINS"] = "https://admin.test.local",
                ["ML_MODEL_PATH"] = "AI/CustomModel.mlnet",
            };

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Issuer"] = "SmartBin",
                    ["Jwt:Audience"] = "SmartBinClients",
                    ["Jwt:ExpiresInMinutes"] = "15",
                    ["Jwt:RefreshTokenExpiresInDays"] = "30",
                    ["EmailSettings:Port"] = "587"
                })
                .AddEnvironmentMappings(k => env.GetValueOrDefault(k))
                .Build();

            Assert.Equal("Server=localhost;Database=TestEnvDb;Trusted_Connection=True;", configuration.GetConnectionString("DefaultConnection"));
            Assert.Equal("test_jwt_signing_key_with_at_least_32_characters!", configuration["Jwt:Key"]);
            Assert.Equal("test_jwt_signing_key_with_at_least_32_characters!", configuration.GetSection("Jwt")["Key"]);
            Assert.Equal("test_otp_hash_key_with_at_least_32_characters!", configuration["Otp:HashKey"]);
            Assert.Equal("smtp.test.local", configuration["EmailSettings:Host"]);
            Assert.Equal("2525", configuration["EmailSettings:Port"]);
            Assert.Equal("noreply@test.local", configuration["EmailSettings:SenderEmail"]);
            Assert.Equal("test-smtp-password-placeholder", configuration["EmailSettings:Password"]);
            Assert.Equal("acc1234567890", configuration["CloudflareR2:AccountId"]);
            Assert.Equal("12345678901234567890123456789012", configuration["CloudflareR2:AccessKeyId"]);
            Assert.Equal("test-r2-secret", configuration["CloudflareR2:SecretAccessKey"]);
            Assert.Equal("ecobin-test", configuration["CloudflareR2:BucketName"]);
            Assert.Equal("https://cdn.test.local", configuration["CloudflareR2:PublicBaseUrl"]);
            Assert.Equal(@"C:\temp\firebase-test.json", configuration["Firebase:ServiceAccountPath"]);
            Assert.Equal("device-api-key-test", configuration["DeviceIngestion:ApiKey"]);
            Assert.Equal("https://admin.test.local", configuration["Cors:AllowedOrigins"]);
            Assert.Equal("AI/CustomModel.mlnet", configuration["MLModel:ModelPath"]);

            var jwtService = new JwtService(configuration);
            var token = jwtService.GenerateAccessToken(
                new ApplicationUser { Id = 1, Email = "admin@test.local", DisplayName = "Admin" },
                "SYS_ADMIN");
            Assert.False(string.IsNullOrWhiteSpace(token));

            var otpService = new OtpService(configuration);
            Assert.True(otpService.IsConfigured());

            var emailService = new EmailService(configuration);
            Assert.True(emailService.IsConfigured());
        }

        [Fact]
        public void EnvironmentVariablesAndDotEnv_OverrideAppSettings_AndPreserveOsEnvPrecedence()
        {
            var tempEnvFile = Path.Combine(Path.GetTempPath(), $"smartbin_env_test_{Guid.NewGuid():N}.env");
            try
            {
                File.WriteAllLines(tempEnvFile, new[]
                {
                    "# Test .env",
                    "JWT_SECRET='dotenv_secret_should_not_override_os_secret_12345'",
                    "OTP_HASH_KEY='dotenv_otp_key_loaded_from_env_file_123456'",
                    "SMTP_PORT=465"
                });

                var processEnv = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["JWT_SECRET"] = "os_level_jwt_secret_at_least_32_characters_long!"
                };

                DotEnvLoader.LoadFromFile(
                    tempEnvFile,
                    (k, v) => processEnv[k] = v,
                    k => processEnv.GetValueOrDefault(k));

                var configuration = new ConfigurationBuilder()
                    .AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["Jwt:Key"] = "appsettings_fallback_key_must_be_overridden",
                        ["EmailSettings:Port"] = "587",
                        ["Otp:HashKey"] = "appsettings_otp_must_be_overridden_32chars"
                    })
                    .AddEnvironmentMappings(k => processEnv.GetValueOrDefault(k))
                    .Build();

                // OS env var preserved over .env and overrides appsettings
                Assert.Equal("os_level_jwt_secret_at_least_32_characters_long!", configuration["Jwt:Key"]);
                // .env overrides appsettings when OS env var was absent
                Assert.Equal("dotenv_otp_key_loaded_from_env_file_123456", configuration["Otp:HashKey"]);
                Assert.Equal("465", configuration["EmailSettings:Port"]);
            }
            finally
            {
                if (File.Exists(tempEnvFile))
                {
                    File.Delete(tempEnvFile);
                }
            }
        }

        [Fact]
        public void ValidateStartupConfiguration_ThrowsClearErrorWithoutSecretValues_WhenMissing()
        {
            var emptyConfig = new ConfigurationBuilder().Build();

            var devEx = Assert.Throws<InvalidOperationException>(() =>
                DotEnvLoader.ValidateStartupConfiguration(emptyConfig, new StubHostEnvironment("Development")));

            Assert.Contains("DATABASE_CONNECTION_STRING", devEx.Message);
            Assert.Contains("JWT_SECRET", devEx.Message);
            Assert.Contains("FIREBASE_SERVICE_ACCOUNT_PATH", devEx.Message);

            var prodConfig = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:DefaultConnection"] = "Server=prod;Database=SmartBin;",
                    ["Jwt:Key"] = "prod_jwt_signing_key_with_at_least_32_characters!",
                    ["Firebase:ServiceAccountPath"] = "/secrets/firebase.json"
                })
                .Build();

            var prodEx = Assert.Throws<InvalidOperationException>(() =>
                DotEnvLoader.ValidateStartupConfiguration(prodConfig, new StubHostEnvironment("Production")));

            Assert.Contains("OTP_HASH_KEY", prodEx.Message);
            Assert.Contains("CLOUDFLARE_R2_ACCOUNT_ID", prodEx.Message);
            Assert.DoesNotContain("prod_jwt_signing_key", prodEx.Message);
        }

        [Fact]
        public void AppSettingsJson_DoesNotContainRealCredentials()
        {
            var contentRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "SmartBin"));
            var appSettingsPath = Path.Combine(contentRoot, "appsettings.json");
            Assert.True(File.Exists(appSettingsPath));

            var config = new ConfigurationBuilder()
                .AddJsonFile(appSettingsPath, optional: false)
                .Build();

            Assert.Null(config.GetConnectionString("DefaultConnection"));
            Assert.Null(config["Jwt:Key"]);
            Assert.Null(config["Otp:HashKey"]);
            Assert.Null(config["EmailSettings:SenderEmail"]);
            Assert.Null(config["EmailSettings:Password"]);
            Assert.Null(config["CloudflareR2:AccountId"]);
            Assert.Null(config["CloudflareR2:AccessKeyId"]);
            Assert.Null(config["CloudflareR2:SecretAccessKey"]);
            Assert.Null(config["Firebase:ServiceAccountPath"]);

            // Non-secret defaults remain intact
            Assert.Equal("SmartBin", config["Jwt:Issuer"]);
            Assert.Equal("SmartBinClients", config["Jwt:Audience"]);
        }
    }
}
