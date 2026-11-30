using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.SharedKernel;

namespace Nosu.BuildingBlocks.Infrastructure.Authentication;

internal sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;

    public UserId? UserId
    {
        get
        {
            var rawId = Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? Principal?.FindFirstValue("sub");

            return Guid.TryParse(rawId, out var parsed)
                ? new UserId(parsed)
                : null;
        }
    }

    public Guid? SessionId
    {
        get
        {
            var rawSessionId = Principal?.FindFirstValue("sid");
            return Guid.TryParse(rawSessionId, out var parsed)
                ? parsed
                : null;
        }
    }

    public string? Email =>
        Principal?.FindFirstValue(ClaimTypes.Email)
        ?? Principal?.FindFirstValue("email");
}
