using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Contracts;
using Nosu.Modules.Identity.Domain.Authorization;
using Nosu.Modules.Identity.Infrastructure.Persistence;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Infrastructure.Security;

internal sealed class RefreshTokenGenerator : IRefreshTokenGenerator
{
    public const int TokenByteLength = 32;

    public GeneratedRefreshToken Generate()
    {
        var bytes = RandomNumberGenerator.GetBytes(TokenByteLength);
        var rawToken = WebEncoders.Base64UrlEncode(bytes);
        var hash = ComputeHash(rawToken);
        return new GeneratedRefreshToken(rawToken, hash);
    }

    public byte[] ComputeHash(string rawToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawToken);
        return SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
    }
}

internal sealed class PermissionProvider(IdentityDbContext dbContext) : IPermissionProvider
{
    private readonly Dictionary<UserId, IReadOnlySet<string>> _requestMemo = [];

    public async Task<IReadOnlySet<string>> GetPermissionsAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        if (_requestMemo.TryGetValue(userId, out var cached))
        {
            return cached;
        }

        var codes = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join r in dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            join rp in dbContext.RolePermissions.AsNoTracking() on r.Id equals rp.RoleId
            join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            where ur.UserId == userId && r.Scope == RoleScope.Platform
            select p.Code)
            .Distinct()
            .ToArrayAsync(cancellationToken);

        IReadOnlySet<string> set = new HashSet<string>(codes, StringComparer.Ordinal);
        _requestMemo[userId] = set;
        return set;
    }
}

internal sealed class PermissionCatalog(IdentityDbContext dbContext) : IPermissionCatalog
{
    public async Task<IReadOnlyList<string>> GetPermissionCodesByRoleAsync(
        string roleCode,
        CancellationToken cancellationToken = default) =>
        await (
            from r in dbContext.Roles.AsNoTracking()
            join rp in dbContext.RolePermissions.AsNoTracking() on r.Id equals rp.RoleId
            join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            where r.Code == roleCode
            orderby p.Code
            select p.Code)
            .Distinct()
            .ToArrayAsync(cancellationToken);
}

internal sealed class HttpClientContext(IHttpContextAccessor httpContextAccessor) : IClientContext
{
    public IPAddress? IpAddress => httpContextAccessor.HttpContext?.Connection.RemoteIpAddress;

    public string? UserAgent => httpContextAccessor.HttpContext?.Request.Headers.UserAgent.ToString();

    public string? CorrelationId => httpContextAccessor.HttpContext?.TraceIdentifier;
}
