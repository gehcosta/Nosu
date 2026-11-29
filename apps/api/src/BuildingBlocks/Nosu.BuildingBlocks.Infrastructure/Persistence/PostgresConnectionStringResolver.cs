using System.Globalization;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace Nosu.BuildingBlocks.Infrastructure.Persistence;

public static class PostgresConnectionStringResolver
{
    public const string DefaultConnectionStringName = "Nosu";
    public const string DefaultPasswordEnvironmentVariable = "POSTGRE_CONNSTRING_PASS";

    private const string _passwordPlaceholderPt = "{senha}";
    private const string _passwordPlaceholderEn = "{password}";
    private const string _internalPlaceholderToken = "__NOSU_PWD_PLACEHOLDER__";

    public static bool TryResolve(
        IConfiguration configuration,
        out string? connectionString,
        string connectionStringName = DefaultConnectionStringName,
        string passwordEnvironmentVariable = DefaultPasswordEnvironmentVariable,
        Func<string, string?>? environmentReader = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionStringName);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordEnvironmentVariable);

        var rawConnectionString = configuration.GetConnectionString(connectionStringName);
        if (string.IsNullOrWhiteSpace(rawConnectionString))
        {
            connectionString = null;
            return false;
        }

        if (ContainsPasswordPlaceholder(rawConnectionString))
        {
            var password = ReadPasswordFromEnvironment(passwordEnvironmentVariable, environmentReader);
            if (string.IsNullOrEmpty(password))
            {
                connectionString = null;
                return false;
            }

            connectionString = Resolve(rawConnectionString, password);
            return true;
        }

        connectionString = Resolve(rawConnectionString);
        return true;
    }

    public static string Resolve(
        string rawConnectionString,
        string? passwordOverride = null,
        string passwordEnvironmentVariable = DefaultPasswordEnvironmentVariable,
        Func<string, string?>? environmentReader = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawConnectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordEnvironmentVariable);

        var trimmed = rawConnectionString.Trim();
        string? resolvedPassword = null;

        if (ContainsPasswordPlaceholder(trimmed))
        {
            resolvedPassword = !string.IsNullOrEmpty(passwordOverride)
                ? passwordOverride
                : ReadPasswordFromEnvironment(passwordEnvironmentVariable, environmentReader);

            if (string.IsNullOrEmpty(resolvedPassword))
            {
                throw new InvalidOperationException(
                    $"PostgreSQL connection string contains a password placeholder, but environment variable '{passwordEnvironmentVariable}' is not set.");
            }
        }

        var sanitized = ReplacePlaceholders(trimmed, _internalPlaceholderToken);

        return IsPostgresUri(sanitized)
            ? BuildFromUri(sanitized, resolvedPassword)
            : BuildFromKeyValue(sanitized, resolvedPassword);
    }

    public static string? ReadPasswordFromEnvironment(
        string variableName = DefaultPasswordEnvironmentVariable,
        Func<string, string?>? environmentReader = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(variableName);

        if (environmentReader is not null)
        {
            return environmentReader(variableName);
        }

        var processValue = Environment.GetEnvironmentVariable(variableName, EnvironmentVariableTarget.Process);
        if (!string.IsNullOrEmpty(processValue))
        {
            return processValue;
        }

        if (OperatingSystem.IsWindows())
        {
            var userValue = Environment.GetEnvironmentVariable(variableName, EnvironmentVariableTarget.User);
            if (!string.IsNullOrEmpty(userValue))
            {
                return userValue;
            }

            var machineValue = Environment.GetEnvironmentVariable(variableName, EnvironmentVariableTarget.Machine);
            if (!string.IsNullOrEmpty(machineValue))
            {
                return machineValue;
            }
        }

        return null;
    }

    private static bool ContainsPasswordPlaceholder(string value) =>
        value.Contains(_passwordPlaceholderPt, StringComparison.OrdinalIgnoreCase) ||
        value.Contains(_passwordPlaceholderEn, StringComparison.OrdinalIgnoreCase);

    private static string ReplacePlaceholders(string value, string replacement) =>
        value
            .Replace(_passwordPlaceholderPt, replacement, StringComparison.OrdinalIgnoreCase)
            .Replace(_passwordPlaceholderEn, replacement, StringComparison.OrdinalIgnoreCase);

    private static bool IsPostgresUri(string value) =>
        value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase) ||
        value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase);

    private static string BuildFromUri(string sanitizedUri, string? resolvedPassword)
    {
        if (!Uri.TryCreate(sanitizedUri, UriKind.Absolute, out var uri) || string.IsNullOrWhiteSpace(uri.Host))
        {
            throw new InvalidOperationException("The configured PostgreSQL URI format is invalid.");
        }

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
        };

        if (!uri.IsDefaultPort && uri.Port > 0)
        {
            builder.Port = uri.Port;
        }

        var database = Uri.UnescapeDataString(uri.AbsolutePath.Trim('/'));
        if (!string.IsNullOrWhiteSpace(database))
        {
            builder.Database = database;
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            var separatorIndex = uri.UserInfo.IndexOf(':', StringComparison.Ordinal);
            if (separatorIndex >= 0)
            {
                var rawUser = uri.UserInfo[..separatorIndex];
                var rawPassword = uri.UserInfo[(separatorIndex + 1)..];

                builder.Username = Uri.UnescapeDataString(rawUser);
                builder.Password = string.Equals(rawPassword, _internalPlaceholderToken, StringComparison.Ordinal)
                    ? resolvedPassword
                    : Uri.UnescapeDataString(rawPassword);
            }
            else
            {
                builder.Username = Uri.UnescapeDataString(uri.UserInfo);
            }
        }

        ApplyUriQueryParameters(builder, uri.Query);

        return builder.ConnectionString;
    }

    private static void ApplyUriQueryParameters(NpgsqlConnectionStringBuilder builder, string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return;
        }

        var trimmedQuery = query.TrimStart('?');
        var pairs = trimmedQuery.Split('&', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var pair in pairs)
        {
            var equalsIndex = pair.IndexOf('=', StringComparison.Ordinal);
            if (equalsIndex <= 0)
            {
                continue;
            }

            var key = Uri.UnescapeDataString(pair[..equalsIndex]).Trim();
            var value = Uri.UnescapeDataString(pair[(equalsIndex + 1)..]).Trim();

            switch (key.ToUpperInvariant())
            {
                case "SSLMODE":
                case "SSL MODE":
                    builder.SslMode = ParseSslMode(value);
                    break;
                case "CHANNEL_BINDING":
                case "CHANNEL BINDING":
                case "CHANNELBINDING":
                    builder.ChannelBinding = ParseChannelBinding(value);
                    break;
                case "APPLICATION_NAME":
                case "APPLICATION NAME":
                    builder.ApplicationName = value;
                    break;
                case "SEARCH_PATH":
                case "SEARCH PATH":
                    builder.SearchPath = value;
                    break;
                case "OPTIONS":
                    builder.Options = value;
                    break;
                case "CONNECT_TIMEOUT":
                case "TIMEOUT":
                    builder.Timeout = int.Parse(value, CultureInfo.InvariantCulture);
                    break;
                case "COMMAND_TIMEOUT":
                case "COMMAND TIMEOUT":
                    builder.CommandTimeout = int.Parse(value, CultureInfo.InvariantCulture);
                    break;
                case "POOLING":
                    builder.Pooling = bool.Parse(value);
                    break;
                case "MIN_POOL_SIZE":
                case "MINIMUM POOL SIZE":
                    builder.MinPoolSize = int.Parse(value, CultureInfo.InvariantCulture);
                    break;
                case "MAX_POOL_SIZE":
                case "MAXIMUM POOL SIZE":
                    builder.MaxPoolSize = int.Parse(value, CultureInfo.InvariantCulture);
                    break;
                default:
                    builder[key.Replace('_', ' ')] = value;
                    break;
            }
        }
    }

    private static SslMode ParseSslMode(string value) =>
        value.ToUpperInvariant() switch
        {
            "DISABLE" => SslMode.Disable,
            "ALLOW" => SslMode.Allow,
            "PREFER" => SslMode.Prefer,
            "REQUIRE" => SslMode.Require,
            "VERIFY-CA" or "VERIFYCA" => SslMode.VerifyCA,
            "VERIFY-FULL" or "VERIFYFULL" => SslMode.VerifyFull,
            _ => throw new InvalidOperationException($"Unsupported PostgreSQL sslmode value '{value}'."),
        };

    private static ChannelBinding ParseChannelBinding(string value) =>
        value.ToUpperInvariant() switch
        {
            "DISABLE" => ChannelBinding.Disable,
            "PREFER" => ChannelBinding.Prefer,
            "REQUIRE" => ChannelBinding.Require,
            _ => throw new InvalidOperationException($"Unsupported PostgreSQL channel_binding value '{value}'."),
        };

    private static string BuildFromKeyValue(string sanitizedConnectionString, string? resolvedPassword)
    {
        NpgsqlConnectionStringBuilder builder;
        try
        {
            builder = new NpgsqlConnectionStringBuilder(sanitizedConnectionString);
        }
        catch (ArgumentException)
        {
            throw new InvalidOperationException("The configured PostgreSQL connection string format is invalid.");
        }

        if (string.Equals(builder.Password, _internalPlaceholderToken, StringComparison.Ordinal))
        {
            builder.Password = resolvedPassword;
        }

        return builder.ConnectionString;
    }
}
