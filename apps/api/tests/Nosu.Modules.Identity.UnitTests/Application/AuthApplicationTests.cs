using System.Net;
using Microsoft.Extensions.Time.Testing;
using Nosu.BuildingBlocks.Application.Abstractions;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Application.Auth.ChangePassword;
using Nosu.Modules.Identity.Application.Auth.Login;
using Nosu.Modules.Identity.Application.Auth.Logout;
using Nosu.Modules.Identity.Application.Auth.Refresh;
using Nosu.Modules.Identity.Application.Auth.Register;
using Nosu.Modules.Identity.Application.Me.GetCurrentUserMenus;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.Authorization;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.SharedKernel;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Nosu.Modules.Identity.UnitTests.Application;

public sealed class AuthApplicationTests
{
    private static readonly DateTimeOffset _now = new(2026, 11, 29, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void CommandsAndResults_ToString_NeverExposePasswordsOrTokens()
    {
        var registerText = new RegisterUserCommand("Ana", "ana@exemplo.com", "Super#Secret123").ToString();
        var loginText = new LoginCommand("ana@exemplo.com", "Super#Secret123").ToString();
        var refreshText = new RefreshSessionCommand("raw-refresh-token-secret").ToString();
        var logoutText = new LogoutCommand("raw-refresh-token-secret", "raw-bearer-jwt-secret").ToString();
        var changeText = new ChangePasswordCommand("Old#Secret123", "New#Secret123").ToString();

        registerText.ShouldNotContain("Super#Secret123");
        loginText.ShouldNotContain("Super#Secret123");
        refreshText.ShouldNotContain("raw-refresh-token-secret");
        logoutText.ShouldNotContain("raw-refresh-token-secret");
        logoutText.ShouldNotContain("raw-bearer-jwt-secret");
        changeText.ShouldNotContain("Old#Secret123");
        changeText.ShouldNotContain("New#Secret123");
    }

    [Fact]
    public async Task RegisterValidator_WhenPasswordIsCommon_ReportsTooCommonErrorCode()
    {
        var commonList = Substitute.For<ICommonPasswordList>();
        commonList.IsCommon("Password@123").Returns(true);
        var validator = new RegisterUserCommandValidator(commonList);

        var result = await validator.ValidateAsync(
            new RegisterUserCommand("Ana", "ana@exemplo.com", "Password@123"),
            TestContext.Current.CancellationToken);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.ErrorCode == IdentityErrors.Password.TooCommon.Code);
    }

    [Fact]
    public async Task RegisterHandler_WhenValid_CreatesUserAssignsDefaultRoleAndLogsSecurityEvent()
    {
        var clock = new FakeTimeProvider(_now);
        var userService = Substitute.For<IIdentityUserService>();
        var roleRepo = Substitute.For<IRoleRepository>();
        var eventRepo = Substitute.For<ISecurityEventRepository>();
        var uow = Substitute.For<IIdentityUnitOfWork>();
        var clientContext = CreateClientContext();

        var defaultRole = new Role(RoleId.New(), Role.DefaultUserCode, RoleScope.Platform, "User", true, _now);
        roleRepo.FindByCodeAsync(Role.DefaultUserCode, Arg.Any<CancellationToken>()).Returns(defaultRole);

        var createdUser = User.Register(
            Email.Create("ana@exemplo.com").Value,
            DisplayName.Create("Ana").Value,
            "$argon2id$v=19$m=19456,t=2,p=1$s$h",
            _now);

        userService.CreateUserAsync(
            Arg.Any<Email>(),
            Arg.Any<DisplayName>(),
            "Casa#Nosu2026",
            defaultRole,
            Arg.Any<CancellationToken>())
            .Returns(Result.Success(createdUser));

        var handler = new RegisterUserCommandHandler(userService, roleRepo, eventRepo, uow, clientContext, clock);

        var result = await handler.Handle(
            new RegisterUserCommand("Ana", "ana@exemplo.com", "Casa#Nosu2026"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(createdUser.Id.Value);
        result.Value.Email.ShouldBe("ana@exemplo.com");
        eventRepo.Received(1).Add(Arg.Is<SecurityEvent>(e =>
            e.EventType == SecurityEventType.UserRegistered &&
            e.UserId == createdUser.Id));
        await uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LoginHandler_WhenEmailDoesNotExist_RunsDummyHashAndLogsFailedEventWithoutUserId()
    {
        var clock = new FakeTimeProvider(_now);
        var userService = Substitute.For<IIdentityUserService>();
        var passwordHasher = Substitute.For<IPasswordHasher>();
        var tokenIssuer = Substitute.For<IAccessTokenIssuer>();
        var refreshGenerator = Substitute.For<IRefreshTokenGenerator>();
        var sessionRepo = Substitute.For<IUserSessionRepository>();
        var eventRepo = Substitute.For<ISecurityEventRepository>();
        var uow = Substitute.For<IIdentityUnitOfWork>();
        var clientContext = CreateClientContext();

        userService.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns((User?)null);

        var handler = new LoginCommandHandler(
            userService,
            passwordHasher,
            tokenIssuer,
            refreshGenerator,
            sessionRepo,
            eventRepo,
            uow,
            clientContext,
            clock);

        var result = await handler.Handle(
            new LoginCommand("missing@exemplo.com", "Casa#Nosu2026"),
            TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(IdentityErrors.Auth.InvalidCredentials);
        passwordHasher.Received(1).VerifyDummy(Arg.Any<string>());
        eventRepo.Received(1).Add(Arg.Is<SecurityEvent>(e =>
            e.EventType == SecurityEventType.LoginFailed &&
            e.UserId == null &&
            e.Metadata == null));
    }

    [Fact]
    public async Task LoginHandler_WhenPasswordExceeds128Chars_ShortCircuitsWithDummyHash()
    {
        var clock = new FakeTimeProvider(_now);
        var userService = Substitute.For<IIdentityUserService>();
        var passwordHasher = Substitute.For<IPasswordHasher>();
        var user = CreateUser();
        userService.FindByEmailAsync(user.NormalizedEmail, Arg.Any<CancellationToken>()).Returns(user);
        userService.IsLockedOutAsync(user, Arg.Any<CancellationToken>()).Returns(false);

        var handler = new LoginCommandHandler(
            userService,
            passwordHasher,
            Substitute.For<IAccessTokenIssuer>(),
            Substitute.For<IRefreshTokenGenerator>(),
            Substitute.For<IUserSessionRepository>(),
            Substitute.For<ISecurityEventRepository>(),
            Substitute.For<IIdentityUnitOfWork>(),
            CreateClientContext(),
            clock);

        var oversizedPassword = new string('A', 250);
        var result = await handler.Handle(
            new LoginCommand(user.Email, oversizedPassword),
            TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(IdentityErrors.Auth.InvalidCredentials);
        passwordHasher.Received(1).VerifyDummy(Arg.Any<string>());
        await userService.DidNotReceive().CheckPasswordAsync(Arg.Any<User>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefreshHandler_WhenTokenAlreadyUsed_RevokesEntireSessionAndLogsReuseDetected()
    {
        var clock = new FakeTimeProvider(_now);
        var user = CreateUser();
        var (session, tokenA) = UserSession.Create(user.Id, [1, 2, 3], IPAddress.Loopback, "UA", _now);
        tokenA.MarkUsed(_now.AddMinutes(1), RefreshTokenId.New());

        var refreshGenerator = Substitute.For<IRefreshTokenGenerator>();
        refreshGenerator.ComputeHash("token-a").Returns([1, 2, 3]);
        var sessionRepo = Substitute.For<IUserSessionRepository>();
        sessionRepo.FindByRefreshTokenHashAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(new RefreshTokenLookup(tokenA, session, user));
        var eventRepo = Substitute.For<ISecurityEventRepository>();
        var uow = Substitute.For<IIdentityUnitOfWork>();

        var handler = new RefreshSessionCommandHandler(
            refreshGenerator,
            sessionRepo,
            Substitute.For<IRefreshTokenConsumer>(),
            Substitute.For<IAccessTokenIssuer>(),
            eventRepo,
            uow,
            CreateClientContext(),
            clock);

        var result = await handler.Handle(new RefreshSessionCommand("token-a"), TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(IdentityErrors.Auth.InvalidRefreshToken);
        await sessionRepo.Received(1).RevokeSessionAsync(
            session.Id,
            SessionRevocationReason.RefreshTokenReuse,
            _now,
            Arg.Any<CancellationToken>());
        eventRepo.Received(1).Add(Arg.Is<SecurityEvent>(e =>
            e.EventType == SecurityEventType.RefreshTokenReuseDetected &&
            e.SessionId == session.Id));
    }

    [Fact]
    public async Task RefreshHandler_WhenSessionAlreadyLoggedOutAndTokenUnused_DoesNotLogReuseAlert()
    {
        var clock = new FakeTimeProvider(_now);
        var user = CreateUser();
        var (session, tokenA) = UserSession.Create(user.Id, [1, 2, 3], IPAddress.Loopback, "UA", _now);
        session.Revoke(SessionRevocationReason.Logout, _now);

        var refreshGenerator = Substitute.For<IRefreshTokenGenerator>();
        refreshGenerator.ComputeHash("token-a").Returns([1, 2, 3]);
        var sessionRepo = Substitute.For<IUserSessionRepository>();
        sessionRepo.FindByRefreshTokenHashAsync(Arg.Any<byte[]>(), Arg.Any<CancellationToken>())
            .Returns(new RefreshTokenLookup(tokenA, session, user));
        var eventRepo = Substitute.For<ISecurityEventRepository>();

        var handler = new RefreshSessionCommandHandler(
            refreshGenerator,
            sessionRepo,
            Substitute.For<IRefreshTokenConsumer>(),
            Substitute.For<IAccessTokenIssuer>(),
            eventRepo,
            Substitute.For<IIdentityUnitOfWork>(),
            CreateClientContext(),
            clock);

        var result = await handler.Handle(new RefreshSessionCommand("token-a"), TestContext.Current.CancellationToken);

        result.IsFailure.ShouldBeTrue();
        eventRepo.DidNotReceive().Add(Arg.Any<SecurityEvent>());
    }

    [Fact]
    public async Task LogoutHandler_WhenOnlyBearerTokenProvided_RevokesSessionBySidImmediately()
    {
        var clock = new FakeTimeProvider(_now);
        var user = CreateUser();
        var (session, _) = UserSession.Create(user.Id, [1, 2, 3], IPAddress.Loopback, "UA", _now);

        var resolver = Substitute.For<IAccessTokenSessionResolver>();
        resolver.TryResolveSessionId("valid-jwt", out Arg.Any<UserSessionId>())
            .Returns(call =>
            {
                call[1] = session.Id;
                return true;
            });

        var sessionRepo = Substitute.For<IUserSessionRepository>();
        sessionRepo.FindByIdAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        var eventRepo = Substitute.For<ISecurityEventRepository>();
        var uow = Substitute.For<IIdentityUnitOfWork>();

        var handler = new LogoutCommandHandler(
            Substitute.For<IRefreshTokenGenerator>(),
            resolver,
            sessionRepo,
            eventRepo,
            uow,
            CreateClientContext(),
            clock);

        var result = await handler.Handle(
            new LogoutCommand(RawRefreshToken: null, RawBearerToken: "valid-jwt"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        await sessionRepo.Received(1).RevokeSessionAsync(
            session.Id,
            SessionRevocationReason.Logout,
            _now,
            Arg.Any<CancellationToken>());
        eventRepo.Received(1).Add(Arg.Is<SecurityEvent>(e =>
            e.EventType == SecurityEventType.LoggedOut &&
            e.SessionId == session.Id));
    }

    [Fact]
    public async Task ChangePasswordHandler_WhenValid_RevokesOtherSessionsAndLogsEvents()
    {
        var clock = new FakeTimeProvider(_now);
        var user = CreateUser();
        var currentSessionId = UserSessionId.New();

        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.IsAuthenticated.Returns(true);
        currentUser.UserId.Returns(user.Id);
        currentUser.SessionId.Returns(currentSessionId.Value);

        var userService = Substitute.For<IIdentityUserService>();
        userService.FindByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        userService.CheckPasswordAsync(user, "Old#Pass123", Arg.Any<CancellationToken>())
            .Returns(PasswordVerificationOutcome.Success);
        userService.ChangePasswordAsync(user, "Old#Pass123", "New#Pass456", Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var sessionRepo = Substitute.For<IUserSessionRepository>();
        sessionRepo.RevokeAllOtherSessionsAsync(
            user.Id,
            currentSessionId,
            SessionRevocationReason.PasswordChanged,
            _now,
            Arg.Any<CancellationToken>()).Returns(2);

        var eventRepo = Substitute.For<ISecurityEventRepository>();
        var uow = Substitute.For<IIdentityUnitOfWork>();

        var handler = new ChangePasswordCommandHandler(
            currentUser,
            userService,
            sessionRepo,
            eventRepo,
            uow,
            CreateClientContext(),
            clock);

        var result = await handler.Handle(
            new ChangePasswordCommand("Old#Pass123", "New#Pass456"),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        eventRepo.Received(1).Add(Arg.Is<SecurityEvent>(e => e.EventType == SecurityEventType.PasswordChanged));
        eventRepo.Received(1).Add(Arg.Is<SecurityEvent>(e => e.EventType == SecurityEventType.SessionsRevoked));
    }

    [Fact]
    public void MenuTree_WhenUserLacksAdminPermissions_OmitsEmptyAdminParentAndInactiveItems()
    {
        var adminId = Guid.CreateVersion7();
        var items = new[]
        {
            new MenuItemReadModel(Guid.CreateVersion7(), null, "home", "menu.home", "/", "home", MenuPlacement.BottomNavigation, 1, "dashboard.access", true),
            new MenuItemReadModel(Guid.CreateVersion7(), null, "inactive", "menu.inactive", "/inactive", "x", MenuPlacement.Overflow, 2, "dashboard.access", false),
            new MenuItemReadModel(adminId, null, "admin", "menu.admin", null, "shield", MenuPlacement.Settings, 10, null, true),
            new MenuItemReadModel(Guid.CreateVersion7(), adminId, "admin.users", "menu.admin.users", "/admin/users", "users", MenuPlacement.Settings, 11, "identity.users.read", true),
        };

        var userPermissions = new HashSet<string>(StringComparer.Ordinal) { "dashboard.access" };
        var userTree = GetCurrentUserMenusQueryHandler.BuildTree(items, userPermissions);

        userTree.Count.ShouldBe(1);
        userTree[0].Code.ShouldBe("home");

        var adminPermissions = new HashSet<string>(StringComparer.Ordinal) { "dashboard.access", "identity.users.read" };
        var adminTree = GetCurrentUserMenusQueryHandler.BuildTree(items, adminPermissions);

        adminTree.Count.ShouldBe(2);
        adminTree[1].Code.ShouldBe("admin");
        adminTree[1].Children.Count.ShouldBe(1);
        adminTree[1].Children[0].Code.ShouldBe("admin.users");
    }

    private static User CreateUser() =>
        User.Register(
            Email.Create("ana@exemplo.com").Value,
            DisplayName.Create("Ana").Value,
            "$argon2id$v=19$m=19456,t=2,p=1$s$h",
            _now);

    private static IClientContext CreateClientContext()
    {
        var context = Substitute.For<IClientContext>();
        context.IpAddress.Returns(IPAddress.Loopback);
        context.UserAgent.Returns("Mozilla/5.0");
        context.CorrelationId.Returns("corr-123");
        return context;
    }
}
