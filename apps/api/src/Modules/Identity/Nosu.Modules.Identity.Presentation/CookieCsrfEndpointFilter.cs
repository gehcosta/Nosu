using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Nosu.BuildingBlocks.Presentation.Results;
using Nosu.Modules.Identity.Domain;

namespace Nosu.Modules.Identity.Presentation;

public sealed class CookieCsrfEndpointFilter(IConfiguration configuration) : IEndpointFilter
{
    public const string ClientHeaderName = "X-Nosu-Client";
    public const string ExpectedClientHeaderValue = "web";

    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var request = context.HttpContext.Request;

        if (!request.Headers.TryGetValue(ClientHeaderName, out var clientHeader) ||
            !string.Equals(clientHeader.ToString().Trim(), ExpectedClientHeaderValue, StringComparison.OrdinalIgnoreCase))
        {
            return ApiResults.Problem(IdentityErrors.Auth.CsrfValidationFailed);
        }

        if (request.Headers.TryGetValue("Origin", out var originValues))
        {
            var rawOrigin = originValues.ToString().Trim();
            if (rawOrigin.Length > 0 && !IsAllowedOrigin(request, rawOrigin))
            {
                return ApiResults.Problem(IdentityErrors.Auth.CsrfValidationFailed);
            }
        }

        return await next(context);
    }

    private bool IsAllowedOrigin(HttpRequest request, string rawOrigin)
    {
        if (!TryNormalizeOrigin(rawOrigin, out var normalizedOrigin))
        {
            return false;
        }

        var selfOrigin = $"{request.Scheme}://{request.Host.Value}";
        if (TryNormalizeOrigin(selfOrigin, out var normalizedSelf) &&
            string.Equals(normalizedOrigin, normalizedSelf, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var allowedConfigured = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        var authAllowed = configuration.GetSection("Auth:AllowedOrigins").Get<string[]>() ?? [];
        var frontendBaseUrl = configuration["Auth:FrontendBaseUrl"];

        foreach (var candidate in allowedConfigured.Concat(authAllowed).Append(frontendBaseUrl))
        {
            if (!string.IsNullOrWhiteSpace(candidate) &&
                TryNormalizeOrigin(candidate, out var normalizedCandidate) &&
                string.Equals(normalizedOrigin, normalizedCandidate, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryNormalizeOrigin(string value, out string normalized)
    {
        normalized = string.Empty;
        if (!Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        normalized = uri.GetLeftPart(UriPartial.Authority);
        return true;
    }
}
