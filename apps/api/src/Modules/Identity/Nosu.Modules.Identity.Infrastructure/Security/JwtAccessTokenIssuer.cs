using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Infrastructure.Security;

internal sealed class JwtAccessTokenIssuer(
    IOptions<JwtOptions> options,
    TimeProvider timeProvider)
    : IAccessTokenIssuer, IAccessTokenSessionResolver
{
    private static readonly JsonWebTokenHandler _tokenHandler = new();

    public AccessTokenResult Issue(UserId userId, string email, UserSessionId sessionId)
    {
        var jwtOptions = options.Value;
        var utcNow = timeProvider.GetUtcNow();
        var expiresAt = utcNow.AddMinutes(jwtOptions.AccessTokenLifetimeMinutes);

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwtOptions.Issuer,
            Audience = jwtOptions.Audience,
            NotBefore = utcNow.UtcDateTime,
            IssuedAt = utcNow.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = credentials,
            Claims = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                [JwtRegisteredClaimNames.Sub] = userId.Value.ToString(),
                [JwtRegisteredClaimNames.Email] = email,
                [JwtRegisteredClaimNames.Jti] = Guid.CreateVersion7().ToString(),
                [JwtRegisteredClaimNames.Sid] = sessionId.Value.ToString(),
            },
        };

        var token = _tokenHandler.CreateToken(descriptor);
        return new AccessTokenResult(token, expiresAt);
    }

    public bool TryResolveSessionId(string bearerToken, out UserSessionId sessionId)
    {
        sessionId = UserSessionId.Empty;

        if (string.IsNullOrWhiteSpace(bearerToken))
        {
            return false;
        }

        var jwtOptions = options.Value;
        var validationParameters = CreateValidationParameters(jwtOptions, timeProvider);
        var validationResult = _tokenHandler.ValidateTokenAsync(bearerToken, validationParameters)
            .GetAwaiter()
            .GetResult();

        if (!validationResult.IsValid || validationResult.ClaimsIdentity is null)
        {
            return false;
        }

        var rawSid = validationResult.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Sid)?.Value;
        if (!Guid.TryParse(rawSid, out var parsedSid) || parsedSid == Guid.Empty)
        {
            return false;
        }

        sessionId = new UserSessionId(parsedSid);
        return true;
    }

    internal static TokenValidationParameters CreateValidationParameters(
        JwtOptions jwtOptions,
        TimeProvider timeProvider) =>
        new()
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ValidateIssuerSigningKey = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ClockSkew = TimeSpan.FromSeconds(jwtOptions.ClockSkewSeconds),
            NameClaimType = JwtRegisteredClaimNames.Sub,
            LifetimeValidator = (notBefore, expires, _, parameters) =>
            {
                var now = timeProvider.GetUtcNow().UtcDateTime;
                var skew = parameters.ClockSkew;

                if (notBefore.HasValue && now < notBefore.Value.Subtract(skew))
                {
                    return false;
                }

                if (!expires.HasValue || now > expires.Value.Add(skew))
                {
                    return false;
                }

                return true;
            },
        };
}
