using Microsoft.EntityFrameworkCore;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain.Authorization;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.SharedKernel;

namespace Nosu.Modules.Identity.Infrastructure.Persistence.Repositories;

internal sealed class RoleRepository(IdentityDbContext dbContext) : IRoleRepository
{
    public Task<Role?> FindByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        dbContext.Roles.FirstOrDefaultAsync(r => r.Code == code, cancellationToken);
}

internal sealed class UserSessionRepository(IdentityDbContext dbContext) : IUserSessionRepository
{
    public void Add(UserSession session) => dbContext.UserSessions.Add(session);

    public void AddRefreshToken(RefreshToken refreshToken) => dbContext.RefreshTokens.Add(refreshToken);

    public Task<UserSession?> FindByIdAsync(UserSessionId sessionId, CancellationToken cancellationToken = default) =>
        dbContext.UserSessions.FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken);

    public async Task<RefreshTokenLookup?> FindByRefreshTokenHashAsync(
        byte[] tokenHash,
        CancellationToken cancellationToken = default)
    {
        var token = await dbContext.RefreshTokens
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (token is null)
        {
            return null;
        }

        var session = await dbContext.UserSessions
            .FirstOrDefaultAsync(s => s.Id == token.SessionId, cancellationToken);

        if (session is null)
        {
            return null;
        }

        var user = await dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == session.UserId, cancellationToken);

        if (user is null)
        {
            return null;
        }

        return new RefreshTokenLookup(token, session, user);
    }

    public async Task<int> RevokeAllOtherSessionsAsync(
        UserId userId,
        UserSessionId currentSessionId,
        SessionRevocationReason reason,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        var sessionsToRevoke = await dbContext.UserSessions
            .Where(s => s.UserId == userId && s.Id != currentSessionId && s.RevokedAt == null)
            .Select(s => s.Id)
            .ToArrayAsync(cancellationToken);

        if (sessionsToRevoke.Length == 0)
        {
            return 0;
        }

        var revokedCount = await dbContext.UserSessions
            .Where(s => sessionsToRevoke.Contains(s.Id) && s.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(s => s.RevokedAt, utcNow)
                    .SetProperty(s => s.RevokedReason, reason),
                cancellationToken);

        await dbContext.RefreshTokens
            .Where(t => sessionsToRevoke.Contains(t.SessionId) && t.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(t => t.RevokedAt, utcNow),
                cancellationToken);

        return revokedCount;
    }

    public async Task RevokeSessionAsync(
        UserSessionId sessionId,
        SessionRevocationReason reason,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        await dbContext.UserSessions
            .Where(s => s.Id == sessionId && s.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(s => s.RevokedAt, utcNow)
                    .SetProperty(s => s.RevokedReason, reason),
                cancellationToken);

        await dbContext.RefreshTokens
            .Where(t => t.SessionId == sessionId && t.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(t => t.RevokedAt, utcNow),
                cancellationToken);
    }
}

internal sealed class RefreshTokenConsumer(IdentityDbContext dbContext) : IRefreshTokenConsumer
{
    public async Task<bool> TryConsumeAsync(
        RefreshTokenId tokenId,
        RefreshTokenId replacedByTokenId,
        DateTimeOffset utcNow,
        CancellationToken cancellationToken = default)
    {
        var affected = await dbContext.RefreshTokens
            .Where(t => t.Id == tokenId && t.UsedAt == null && t.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(t => t.UsedAt, utcNow)
                    .SetProperty(t => t.ReplacedByTokenId, replacedByTokenId),
                cancellationToken);

        return affected == 1;
    }
}

internal sealed class SecurityEventRepository(IdentityDbContext dbContext) : ISecurityEventRepository
{
    public void Add(SecurityEvent securityEvent) => dbContext.SecurityEvents.Add(securityEvent);
}

internal sealed class CurrentUserReader(IdentityDbContext dbContext) : ICurrentUserReader
{
    public async Task<CurrentUserReadModel?> GetByIdAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new
            {
                u.Id,
                u.Email,
                u.DisplayName,
                IsEmailConfirmed = u.EmailConfirmedAt != null,
                u.CreatedAt,
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return null;
        }

        var roles = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join r in dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where ur.UserId == userId && r.Scope == RoleScope.Platform
            orderby r.Code
            select r.Code)
            .Distinct()
            .ToArrayAsync(cancellationToken);

        var permissions = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join r in dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            join rp in dbContext.RolePermissions.AsNoTracking() on r.Id equals rp.RoleId
            join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            where ur.UserId == userId && r.Scope == RoleScope.Platform
            orderby p.Code
            select p.Code)
            .Distinct()
            .ToArrayAsync(cancellationToken);

        return new CurrentUserReadModel(
            user.Id.Value,
            user.Email,
            user.DisplayName,
            user.IsEmailConfirmed,
            user.CreatedAt,
            roles,
            permissions);
    }
}

internal sealed class MenuReader(IdentityDbContext dbContext) : IMenuReader
{
    public async Task<IReadOnlyList<MenuItemReadModel>> GetActiveMenusAsync(
        CancellationToken cancellationToken = default)
    {
        var rows = await (
            from m in dbContext.MenuItems.AsNoTracking()
            join p in dbContext.Permissions.AsNoTracking()
                on m.RequiredPermissionId equals p.Id into perms
            from perm in perms.DefaultIfEmpty()
            where m.IsActive
            orderby m.SortOrder, m.Code
            select new
            {
                m.Id,
                m.ParentId,
                m.Code,
                m.LabelKey,
                m.Route,
                m.Icon,
                m.Placement,
                m.SortOrder,
                RequiredPermissionCode = perm != null ? perm.Code : null,
                m.IsActive,
            })
            .ToArrayAsync(cancellationToken);

        return rows
            .Select(r => new MenuItemReadModel(
                r.Id.Value,
                r.ParentId?.Value,
                r.Code,
                r.LabelKey,
                r.Route,
                r.Icon,
                r.Placement,
                r.SortOrder,
                r.RequiredPermissionCode,
                r.IsActive))
            .ToArray();
    }
}
