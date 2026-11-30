using System.Net;
using Microsoft.Extensions.Time.Testing;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.Authorization;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.SharedKernel;
using Shouldly;
using Xunit;

namespace Nosu.Modules.Identity.UnitTests.Domain;

public sealed class UserDomainTests
{
    private static readonly DateTimeOffset _baseTime = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RecordFailedLogin_RnAuth03_LocksAccountOnFifthFailureWithin15Minutes()
    {
        var clock = new FakeTimeProvider(_baseTime);
        var user = CreateUser(clock.GetUtcNow());

        for (var i = 0; i < 4; i++)
        {
            var locked = user.RecordFailedLogin(clock.GetUtcNow());
            locked.ShouldBeFalse();
            user.IsLockedOut(clock.GetUtcNow()).ShouldBeFalse();
            clock.Advance(TimeSpan.FromMinutes(2));
        }

        var lockedOnFifth = user.RecordFailedLogin(clock.GetUtcNow());

        lockedOnFifth.ShouldBeTrue();
        user.IsLockedOut(clock.GetUtcNow()).ShouldBeTrue();
        user.LockoutEndAt.ShouldBe(clock.GetUtcNow().AddMinutes(15));

        clock.Advance(TimeSpan.FromMinutes(15));
        user.IsLockedOut(clock.GetUtcNow()).ShouldBeFalse();
    }

    [Fact]
    public void RecordFailedLogin_WhenPreviousFailuresAreOutside15MinuteWindow_ResetsCounter()
    {
        var clock = new FakeTimeProvider(_baseTime);
        var user = CreateUser(clock.GetUtcNow());

        for (var i = 0; i < 4; i++)
        {
            user.RecordFailedLogin(clock.GetUtcNow()).ShouldBeFalse();
        }

        clock.Advance(TimeSpan.FromMinutes(16));

        var locked = user.RecordFailedLogin(clock.GetUtcNow());

        locked.ShouldBeFalse();
        user.AccessFailedCount.ShouldBe(1);
        user.IsLockedOut(clock.GetUtcNow()).ShouldBeFalse();
    }

    [Fact]
    public void RecordSuccessfulLogin_ClearsFailureCounterAndSetsLastLoginAt()
    {
        var clock = new FakeTimeProvider(_baseTime);
        var user = CreateUser(clock.GetUtcNow());
        user.RecordFailedLogin(clock.GetUtcNow());
        user.RecordFailedLogin(clock.GetUtcNow());

        clock.Advance(TimeSpan.FromMinutes(1));
        user.RecordSuccessfulLogin(clock.GetUtcNow());

        user.AccessFailedCount.ShouldBe(0);
        user.LastAccessFailedAt.ShouldBeNull();
        user.LockoutEndAt.ShouldBeNull();
        user.LastLoginAt.ShouldBe(clock.GetUtcNow());
    }

    [Fact]
    public void ChangePasswordHash_RotatesSecurityStampAndUpdatesTimestamp()
    {
        var clock = new FakeTimeProvider(_baseTime);
        var user = CreateUser(clock.GetUtcNow());
        var previousStamp = user.SecurityStamp;

        clock.Advance(TimeSpan.FromHours(1));
        user.ChangePasswordHash("$argon2id$v=19$m=19456,t=2,p=1$new$hash", clock.GetUtcNow());

        user.SecurityStamp.ShouldNotBe(previousStamp);
        user.PasswordChangedAt.ShouldBe(clock.GetUtcNow());
    }

    [Fact]
    public void AssignRole_WhenRoleIsHouseholdScoped_ReturnsInvalidScopeError()
    {
        var user = CreateUser(_baseTime);
        var householdRole = new Role(
            RoleId.New(),
            "Administrator",
            RoleScope.Household,
            "Household admin",
            isSystem: true,
            _baseTime);

        var result = user.AssignRole(householdRole, _baseTime);

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(IdentityErrors.Role.InvalidScope);
        user.UserRoles.ShouldBeEmpty();
    }

    [Fact]
    public void AssignRole_WhenPlatformRoleAssignedTwice_IsIdempotent()
    {
        var user = CreateUser(_baseTime);
        var platformRole = new Role(
            RoleId.New(),
            Role.DefaultUserCode,
            RoleScope.Platform,
            "Default user",
            isSystem: true,
            _baseTime);

        user.AssignRole(platformRole, _baseTime).IsSuccess.ShouldBeTrue();
        user.AssignRole(platformRole, _baseTime).IsSuccess.ShouldBeTrue();

        user.UserRoles.Count.ShouldBe(1);
    }

    private static User CreateUser(DateTimeOffset utcNow) =>
        User.Register(
            Email.Create("ana@exemplo.com").Value,
            DisplayName.Create("Ana").Value,
            "$argon2id$v=19$m=19456,t=2,p=1$salt$hash",
            utcNow);
}

public sealed class UserSessionDomainTests
{
    private static readonly DateTimeOffset _baseTime = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RotateRefreshToken_WhenValid_MarksOldUsedAndExtendsSessionExpiration()
    {
        var clock = new FakeTimeProvider(_baseTime);
        var (session, tokenA) = UserSession.Create(
            UserId.New(),
            [1, 2, 3, 4],
            IPAddress.Loopback,
            "MobileBrowser/1.0",
            clock.GetUtcNow());

        clock.Advance(TimeSpan.FromDays(5));
        var rotateResult = session.RotateRefreshToken(tokenA, [5, 6, 7, 8], clock.GetUtcNow());

        rotateResult.IsSuccess.ShouldBeTrue();
        tokenA.UsedAt.ShouldBe(clock.GetUtcNow());
        tokenA.ReplacedByTokenId.ShouldBe(rotateResult.Value.Id);
        session.ExpiresAt.ShouldBe(clock.GetUtcNow().AddDays(30));
        session.LastRefreshedAt.ShouldBe(clock.GetUtcNow());
    }

    [Fact]
    public void RotateRefreshToken_RnAuth04_WhenTokenAlreadyUsed_RevokesEntireSessionFamily()
    {
        var clock = new FakeTimeProvider(_baseTime);
        var (session, tokenA) = UserSession.Create(
            UserId.New(),
            [1, 2, 3, 4],
            IPAddress.Loopback,
            "MobileBrowser/1.0",
            clock.GetUtcNow());

        clock.Advance(TimeSpan.FromMinutes(10));
        var tokenB = session.RotateRefreshToken(tokenA, [5, 6, 7, 8], clock.GetUtcNow()).Value;

        clock.Advance(TimeSpan.FromMinutes(1));
        var reuseResult = session.RotateRefreshToken(tokenA, [9, 10, 11, 12], clock.GetUtcNow());

        reuseResult.IsFailure.ShouldBeTrue();
        reuseResult.Error.ShouldBe(IdentityErrors.Auth.InvalidRefreshToken);
        session.RevokedAt.ShouldBe(clock.GetUtcNow());
        session.RevokedReason.ShouldBe(SessionRevocationReason.RefreshTokenReuse);
        tokenB.RevokedAt.ShouldBe(clock.GetUtcNow());
        session.IsActive(clock.GetUtcNow()).ShouldBeFalse();
    }

    [Fact]
    public void Revoke_WhenCalledMultipleTimes_IsIdempotentAndPreservesOriginalReason()
    {
        var clock = new FakeTimeProvider(_baseTime);
        var (session, tokenA) = UserSession.Create(
            UserId.New(),
            [1, 2, 3, 4],
            IPAddress.Loopback,
            "MobileBrowser/1.0",
            clock.GetUtcNow());

        session.Revoke(SessionRevocationReason.Logout, clock.GetUtcNow());
        var firstRevokedAt = session.RevokedAt;

        clock.Advance(TimeSpan.FromMinutes(5));
        session.Revoke(SessionRevocationReason.PasswordChanged, clock.GetUtcNow());

        session.RevokedAt.ShouldBe(firstRevokedAt);
        session.RevokedReason.ShouldBe(SessionRevocationReason.Logout);
        tokenA.RevokedAt.ShouldBe(firstRevokedAt);
    }
}
