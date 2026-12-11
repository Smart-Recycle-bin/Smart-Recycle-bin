using Microsoft.Extensions.Configuration;

namespace SmartBin.Common
{
    /// <summary>
    /// Minimal zero-dependency loader for optional local <c>.env</c> files and
    /// explicit configuration-provider mappings from flat environment variable names
    /// to existing ASP.NET Core configuration keys.
    /// Precedence: Command-line args &gt; OS Env Vars &gt; .env &gt; User Secrets &gt; appsettings.{Env}.json &gt; appsettings.json.
    /// </summary>
    public static class DotEnvLoader
    {
        private static readonly (string EnvVar, string ConfigKey)[] OrderedMappings =
        [
            ("DATABASE_CONNECTION_STRING", "ConnectionStrings:DefaultConnection"),
            ("JWT_SECRET", "Jwt:Key"),
            ("JWT_ISSUER", "Jwt:Issuer"),
            ("JWT_AUDIENCE", "Jwt:Audience"),
            ("JWT_EXPIRES_IN_MINUTES", "Jwt:ExpiresInMinutes"),
            ("JWT_REFRESH_TOKEN_EXPIRES_IN_DAYS", "Jwt:RefreshTokenExpiresInDays"),
            ("OTP_HASH_KEY", "Otp:HashKey"),
            ("SMTP_HOST", "EmailSettings:Host"),
            ("SMTP_PORT", "EmailSettings:Port"),
            ("SMTP_SENDER_EMAIL", "EmailSettings:SenderEmail"),
            ("SMTP_PASSWORD", "EmailSettings:Password"),
            ("CLOUDFLARE_R2_ACCOUNT_ID", "CloudflareR2:AccountId"),
            ("CLOUDFLARE_R2_ACCESS_KEY", "CloudflareR2:AccessKeyId"),
            ("CLOUDFLARE_R2_ACCESS_KEY_ID", "CloudflareR2:AccessKeyId"),
            ("CLOUDFLARE_R2_SECRET_KEY", "CloudflareR2:SecretAccessKey"),
            ("CLOUDFLARE_R2_SECRET_ACCESS_KEY", "CloudflareR2:SecretAccessKey"),
            ("CLOUDFLARE_R2_BUCKET_NAME", "CloudflareR2:BucketName"),
            ("CLOUDFLARE_R2_PUBLIC_BASE_URL", "CloudflareR2:PublicBaseUrl"),
            ("FIREBASE_SERVICE_ACCOUNT_PATH", "Firebase:ServiceAccountPath"),
            ("DEVICE_INGESTION_API_KEY", "DeviceIngestion:ApiKey"),
            ("CORS_ALLOWED_ORIGINS", "Cors:AllowedOrigins"),
            ("ML_MODEL_PATH", "MLModel:ModelPath"),
        ];

        /// <summary>
        /// Explicit mapping from flat environment variable names to ASP.NET Core configuration keys.
        /// </summary>
        public static IReadOnlyDictionary<string, string> EnvironmentKeyMappings { get; } =
            BuildMappingsDictionary();

        private static Dictionary<string, string> BuildMappingsDictionary()
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (envVar, configKey) in OrderedMappings)
            {
                dict[envVar] = configKey;
            }
            return dict;
        }

        public static void LoadIfPresent(string[]? args = null)
        {
            if (IsTestingEnvironment(args))
            {
                return;
            }

            var envFilePath = FindEnvFile(Directory.GetCurrentDirectory())
                ?? FindEnvFile(AppContext.BaseDirectory);

            if (envFilePath != null)
            {
                LoadFromFile(envFilePath);
            }
        }

        /// <summary>
        /// Reads key=value pairs from <paramref name="envFilePath"/> into process environment variables
        /// without overwriting any variables already defined by the host environment.
        /// </summary>
        public static void LoadFromFile(
            string envFilePath,
            Action<string, string?>? setEnvironmentVariable = null,
            Func<string, string?>? getEnvironmentVariable = null)
        {
            if (string.IsNullOrWhiteSpace(envFilePath) || !File.Exists(envFilePath))
            {
                return;
            }

            var getEnv = getEnvironmentVariable ?? Environment.GetEnvironmentVariable;
            var setEnv = setEnvironmentVariable ?? Environment.SetEnvironmentVariable;

            foreach (var rawLine in File.ReadLines(envFilePath))
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                {
                    continue;
                }

                if (line.StartsWith("export ", StringComparison.Ordinal))
                {
                    line = line[7..].TrimStart();
                }

                var separatorIndex = line.IndexOf('=');
                if (separatorIndex <= 0)
                {
                    continue;
                }

                var key = line[..separatorIndex].Trim();
                if (string.IsNullOrEmpty(key))
                {
                    continue;
                }

                // Preserve OS-level environment variables (highest env precedence).
                if (getEnv(key) is not null)
                {
                    continue;
                }

                var value = ParseValue(line[(separatorIndex + 1)..].Trim());
                setEnv(key, value);
            }
        }

        /// <summary>
        /// Registers an <see cref="IConfigurationSource"/> that maps flat environment variable names
        /// (e.g. <c>JWT_SECRET</c>, <c>DATABASE_CONNECTION_STRING</c>) onto existing ASP.NET Core
        /// configuration paths (e.g. <c>Jwt:Key</c>, <c>ConnectionStrings:DefaultConnection</c>)
        /// without modifying any configuration consumers.
        /// </summary>
        public static IConfigurationBuilder AddEnvironmentMappings(
            this IConfigurationBuilder configurationBuilder,
            Func<string, string?>? getEnvironmentVariable = null)
        {
            ArgumentNullException.ThrowIfNull(configurationBuilder);

            var source = new MappedEnvironmentVariablesConfigurationSource(getEnvironmentVariable);
            var cmdIndex = -1;
            for (var i = 0; i < configurationBuilder.Sources.Count; i++)
            {
                if (configurationBuilder.Sources[i] is Microsoft.Extensions.Configuration.CommandLine.CommandLineConfigurationSource)
                {
                    cmdIndex = i;
                    break;
                }
            }

            if (cmdIndex >= 0)
            {
                configurationBuilder.Sources.Insert(cmdIndex, source);
            }
            else
            {
                configurationBuilder.Sources.Add(source);
            }

            return configurationBuilder;
        }

        /// <summary>
        /// Validates that required secrets and configuration values are present at startup without revealing values.
        /// </summary>
        public static void ValidateStartupConfiguration(IConfiguration configuration, IHostEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(configuration);
            ArgumentNullException.ThrowIfNull(environment);

            var errors = new List<string>();

            var connectionString = configuration.GetConnectionString("DefaultConnection");
            if (IsMissingOrPlaceholder(connectionString))
            {
                errors.Add("ConnectionStrings:DefaultConnection (env: DATABASE_CONNECTION_STRING or ConnectionStrings__DefaultConnection)");
            }

            var jwtKey = configuration["Jwt:Key"];
            if (IsMissingOrPlaceholder(jwtKey) || System.Text.Encoding.UTF8.GetByteCount(jwtKey!) < 32)
            {
                errors.Add("Jwt:Key (env: JWT_SECRET or Jwt__Key; minimum 32 UTF-8 bytes)");
            }

            if (!environment.IsEnvironment("Testing"))
            {
                var firebasePath = configuration["Firebase:ServiceAccountPath"];
                if (IsMissingOrPlaceholder(firebasePath))
                {
                    errors.Add("Firebase:ServiceAccountPath (env: FIREBASE_SERVICE_ACCOUNT_PATH or Firebase__ServiceAccountPath)");
                }
            }

            if (!environment.IsDevelopment() && !environment.IsEnvironment("Testing"))
            {
                var otpHashKey = configuration["Otp:HashKey"];
                if (IsMissingOrPlaceholder(otpHashKey) || otpHashKey!.Trim().Length < 32)
                {
                    errors.Add("Otp:HashKey (env: OTP_HASH_KEY or Otp__HashKey; minimum 32 characters)");
                }

                var r2AccountId = configuration["CloudflareR2:AccountId"];
                var r2AccessKeyId = configuration["CloudflareR2:AccessKeyId"];
                var r2SecretAccessKey = configuration["CloudflareR2:SecretAccessKey"];
                var r2BucketName = configuration["CloudflareR2:BucketName"];
                var r2PublicBaseUrl = configuration["CloudflareR2:PublicBaseUrl"];

                if (IsMissingOrPlaceholder(r2AccountId) ||
                    IsMissingOrPlaceholder(r2AccessKeyId) ||
                    r2AccessKeyId!.Trim().Length != 32 ||
                    IsMissingOrPlaceholder(r2SecretAccessKey) ||
                    IsMissingOrPlaceholder(r2BucketName) ||
                    IsMissingOrPlaceholder(r2PublicBaseUrl) ||
                    !Uri.TryCreate(r2PublicBaseUrl!.Trim(), UriKind.Absolute, out var r2Uri) ||
                    r2Uri.Scheme != Uri.UriSchemeHttps)
                {
                    errors.Add("CloudflareR2 (env: CLOUDFLARE_R2_ACCOUNT_ID, CLOUDFLARE_R2_ACCESS_KEY_ID, CLOUDFLARE_R2_SECRET_ACCESS_KEY, CLOUDFLARE_R2_BUCKET_NAME, CLOUDFLARE_R2_PUBLIC_BASE_URL)");
                }
            }

            if (errors.Count > 0)
            {
                throw new InvalidOperationException(
                    $"Missing or invalid required backend configuration: {string.Join("; ", errors)}. " +
                    "Configure these via a local .env file, environment variables, or .NET User Secrets.");
            }
        }

        private static bool IsMissingOrPlaceholder(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return true;
            }

            var trimmed = value.Trim();
            return trimmed.StartsWith('<') && trimmed.EndsWith('>');
        }

        private static bool IsTestingEnvironment(string[]? args)
        {
            var envName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
                ?? Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");

            if (string.Equals(envName, "Testing", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (args != null)
            {
                for (var i = 0; i < args.Length - 1; i++)
                {
                    if ((string.Equals(args[i], "--environment", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(args[i], "-e", StringComparison.OrdinalIgnoreCase)) &&
                        string.Equals(args[i + 1], "Testing", StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static string? FindEnvFile(string? startDirectory)
        {
            if (string.IsNullOrWhiteSpace(startDirectory) || !Directory.Exists(startDirectory))
            {
                return null;
            }

            var dir = new DirectoryInfo(startDirectory);
            for (var depth = 0; dir != null && depth < 6; depth++)
            {
                var candidate = Path.Combine(dir.FullName, ".env");
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                dir = dir.Parent;
            }

            return null;
        }

        private static string ParseValue(string rawValue)
        {
            if (rawValue.Length >= 2 && rawValue[0] == '"' && rawValue[^1] == '"')
            {
                return rawValue[1..^1]
                    .Replace("\\\"", "\"", StringComparison.Ordinal)
                    .Replace("\\\\", "\\", StringComparison.Ordinal);
            }

            if (rawValue.Length >= 2 && rawValue[0] == '\'' && rawValue[^1] == '\'')
            {
                return rawValue[1..^1];
            }

            var commentIndex = rawValue.IndexOf(" #", StringComparison.Ordinal);
            return commentIndex >= 0 ? rawValue[..commentIndex].TrimEnd() : rawValue;
        }

        private sealed class MappedEnvironmentVariablesConfigurationSource(
            Func<string, string?>? getEnvironmentVariable) : IConfigurationSource
        {
            public IConfigurationProvider Build(IConfigurationBuilder builder)
                => new MappedEnvironmentVariablesConfigurationProvider(getEnvironmentVariable);
        }

        private sealed class MappedEnvironmentVariablesConfigurationProvider(
            Func<string, string?>? getEnvironmentVariable) : ConfigurationProvider
        {
            private readonly Func<string, string?> _getEnv = getEnvironmentVariable ?? Environment.GetEnvironmentVariable;

            public override void Load()
            {
                var data = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

                foreach (var (envVar, configKey) in OrderedMappings)
                {
                    // Standard ASP.NET Core double-underscore env vars (e.g. Jwt__Key) take precedence if explicitly set.
                    var canonicalEnvVar = configKey.Replace(":", "__", StringComparison.Ordinal);
                    if (_getEnv(canonicalEnvVar) is not null)
                    {
                        continue;
                    }

                    var value = _getEnv(envVar);
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        data[configKey] = value;
                    }
                }

                Data = data;
            }
        }
    }
}
