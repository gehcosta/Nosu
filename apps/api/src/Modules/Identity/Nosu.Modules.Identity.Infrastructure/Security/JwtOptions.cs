using System.Text;
using Microsoft.Extensions.Options;

namespace Nosu.Modules.Identity.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public const int MinimumSigningKeyBytes = 32;

    public string Issuer { get; set; } = "nosu-api";

    public string Audience { get; set; } = "nosu-app";

    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenLifetimeMinutes { get; set; } = 15;

    public int ClockSkewSeconds { get; set; } = 30;
}

internal sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            return ValidateOptionsResult.Fail("Jwt:Issuer is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            return ValidateOptionsResult.Fail("Jwt:Audience is required.");
        }

        if (string.IsNullOrWhiteSpace(options.SigningKey) ||
            Encoding.UTF8.GetByteCount(options.SigningKey) < JwtOptions.MinimumSigningKeyBytes)
        {
            return ValidateOptionsResult.Fail(
                $"Jwt:SigningKey is required and must be at least {JwtOptions.MinimumSigningKeyBytes} bytes (256 bits).");
        }

        if (options.AccessTokenLifetimeMinutes <= 0)
        {
            return ValidateOptionsResult.Fail("Jwt:AccessTokenLifetimeMinutes must be positive.");
        }

        if (options.ClockSkewSeconds is < 0 or > 30)
        {
            return ValidateOptionsResult.Fail("Jwt:ClockSkewSeconds must be between 0 and 30 seconds.");
        }

        return ValidateOptionsResult.Success;
    }
}
