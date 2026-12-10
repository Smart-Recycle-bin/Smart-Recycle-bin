namespace SmartBin.Common
{
    /// <summary>
    /// Minimal zero-dependency loader for optional local <c>.env</c> files.
    /// Populates process environment variables only when not already set by the OS,
    /// preserving standard ASP.NET Core configuration precedence and appsettings fallback.
    /// </summary>
    public static class DotEnvLoader
    {
        public static void LoadIfPresent(string[]? args = null)
        {
            if (IsTestingEnvironment(args))
            {
                return;
            }

            var envFilePath = FindEnvFile(Directory.GetCurrentDirectory())
                ?? FindEnvFile(AppContext.BaseDirectory);

            if (envFilePath == null)
            {
                return;
            }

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
                if (Environment.GetEnvironmentVariable(key) is not null)
                {
                    continue;
                }

                var value = ParseValue(line[(separatorIndex + 1)..].Trim());
                Environment.SetEnvironmentVariable(key, value);
            }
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
    }
}
