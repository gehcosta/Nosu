using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Application.Auth.ForgotPassword;
using Nosu.Modules.Identity.Application.Auth.ResetPassword;
using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.PasswordReset;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.Modules.Identity.Presentation;
using Nosu.SharedKernel;
using NSubstitute;
using Shouldly;
using Xunit;

namespace Nosu.Modules.Identity.UnitTests.Application;

public sealed class PasswordRecoveryAndCsrfTests
{
    private const string _strongPassword = "Nova Casa # Nosu 2027";
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero));
    private readonly IIdentityUserService _userService = Substitute.For<IIdentityUserService>();
    private readonly IRefreshTokenGenerator _tokenGenerator = Substitute.For<IRefreshTokenGenerator>();
    private readonly IPasswordResetTokenRepository _resetTokenRepo = Substitute.For<IPasswordResetTokenRepository>();
    private readonly IPasswordResetEmailSender _emailSender = Substitute.For<IPasswordResetEmailSender>();
    private readonly IUserSessionRepository _sessionRepo = Substitute.For<IUserSessionRepository>();
    private readonly ISecurityEventRepository _securityEvents = Substitute.For<ISecurityEventRepository>();
    private readonly IIdentityUnitOfWork _unitOfWork = Substitute.For<IIdentityUnitOfWork>();
    private readonly IClientContext _clientContext = Substitute.For<IClientContext>();
    private readonly ICommonPasswordList _commonPasswords = Substitute.For<ICommonPasswordList>();

    public PasswordRecoveryAndCsrfTests()
    {
        _clientContext.IpAddress.Returns(IPAddress.Loopback);
        _clientContext.UserAgent.Returns("NosuUnitTest/1.0");
        _clientContext.CorrelationId.Returns("corr-recovery-1");
        _commonPasswords.IsCommon(Arg.Any<string>()).Returns(false);

        _unitOfWork
            .ExecuteInTransactionAsync(Arg.Any<Func<CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var action = callInfo.Arg<Func<CancellationToken, Task>>();
                var ct = callInfo.Arg<CancellationToken>();
                return action(ct);
            });
    }

    private User CreateActiveUser(string email = "ana@nosu.test") =>
        User.Register(
            Email.Create(email).Value,
            DisplayName.Create("Ana").Value,
            "$argon2id$v=19$m=19456,t=2,p=1$c2FsdA$aGFzaA",
            _clock.GetUtcNow());

    [Fact]
    public void PasswordResetToken_Create_Sets1HourExpiryAndInvalidatesOnUseOrRevoke()
    {
        var now = _clock.GetUtcNow();
        var token = PasswordResetToken.Create(UserId.New(), SHA256.HashData("raw"u8), now);

        token.ExpiresAt.ShouldBe(now.AddHours(1));
        token.IsUsable(now.AddMinutes(59)).ShouldBeTrue();
        token.IsUsable(now.AddHours(1)).ShouldBeFalse();

        token.MarkUsed(now.AddMinutes(10));
        token.IsUsable(now.AddMinutes(11)).ShouldBeFalse();

        var second = PasswordResetToken.Create(UserId.New(), SHA256.HashData("raw2"u8), now);
        second.Revoke(now.AddMinutes(5));
        second.IsUsable(now.AddMinutes(6)).ShouldBeFalse();
    }

    [Fact]
    public void Commands_ToString_RedactSensitiveEmailTokenAndPassword()
    {
        var forgotText = new RequestPasswordResetCommand("secret@nosu.test").ToString();
        forgotText.ShouldNotContain("secret@nosu.test");
        forgotText.ShouldContain("[REDACTED]");

        var resetText = new ResetPasswordCommand("raw-secret-token-123", "Super#Secret2026").ToString();
        resetText.ShouldNotContain("raw-secret-token-123");
        resetText.ShouldNotContain("Super#Secret2026");
        resetText.ShouldContain("[REDACTED]");
    }

    [Fact]
    public async Task RequestPasswordReset_WhenUserMissingOrDisabled_ReturnsSuccessWithoutSendingEmailOrPersistingToken()
    {
        var ct = TestContext.Current.CancellationToken;
        _userService.FindByEmailAsync("MISSING@NOSU.TEST", ct).Returns((User?)null);

        var handler = new RequestPasswordResetCommandHandler(
            _userService,
            _tokenGenerator,
            _resetTokenRepo,
            _emailSender,
            _securityEvents,
            _unitOfWork,
            _clientContext,
            _clock);

        var result = await handler.Handle(new RequestPasswordResetCommand("missing@nosu.test"), ct);

        result.IsSuccess.ShouldBeTrue();
        _resetTokenRepo.DidNotReceive().Add(Arg.Any<PasswordResetToken>());
        await _emailSender.DidNotReceiveWithAnyArgs()
            .SendPasswordResetAsync(default!, default!, default!, default, ct);
        _securityEvents.DidNotReceive().Add(Arg.Any<SecurityEvent>());
    }

    [Fact]
    public async Task RequestPasswordReset_WhenUserActive_RevokesPendingPersistsTokenAuditsAndSendsEmail()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = CreateActiveUser();
        var hash = SHA256.HashData("opaque-reset-token"u8);

        _userService.FindByEmailAsync(user.NormalizedEmail, ct).Returns(user);
        _tokenGenerator.Generate().Returns(new GeneratedRefreshToken("opaque-reset-token", hash));

        var handler = new RequestPasswordResetCommandHandler(
            _userService,
            _tokenGenerator,
            _resetTokenRepo,
            _emailSender,
            _securityEvents,
            _unitOfWork,
            _clientContext,
            _clock);

        var result = await handler.Handle(new RequestPasswordResetCommand(user.Email), ct);

        result.IsSuccess.ShouldBeTrue();
        await _resetTokenRepo.Received(1).RevokeAllPendingAsync(user.Id, _clock.GetUtcNow(), ct);
        _resetTokenRepo.Received(1).Add(Arg.Is<PasswordResetToken>(t =>
            t.UserId == user.Id && t.ExpiresAt == _clock.GetUtcNow().AddHours(1)));
        _securityEvents.Received(1).Add(Arg.Is<SecurityEvent>(e =>
            e.EventType == SecurityEventType.PasswordResetRequested &&
            e.UserId == user.Id &&
            (e.Metadata == null || !e.Metadata.Contains("opaque-reset-token", StringComparison.Ordinal))));
        await _emailSender.Received(1).SendPasswordResetAsync(
            user.Email,
            user.DisplayName,
            "opaque-reset-token",
            _clock.GetUtcNow().AddHours(1),
            ct);
    }

    [Fact]
    public async Task ResetPasswordValidator_WhenPasswordWeak_FailsWithPolicyCodes()
    {
        var ct = TestContext.Current.CancellationToken;
        var validator = new ResetPasswordCommandValidator(_commonPasswords);

        var validation = await validator.ValidateAsync(
            new ResetPasswordCommand("valid-token", "fraca"),
            ct);

        validation.IsValid.ShouldBeFalse();
        validation.Errors.Select(e => e.ErrorCode).ShouldContain(IdentityErrors.Password.TooShort.Code);
        validation.Errors.Select(e => e.ErrorCode).ShouldContain(IdentityErrors.Password.MissingUppercase.Code);
        validation.Errors.Select(e => e.ErrorCode).ShouldContain(IdentityErrors.Password.MissingDigit.Code);
        validation.Errors.Select(e => e.ErrorCode).ShouldContain(IdentityErrors.Password.MissingSpecialCharacter.Code);
    }

    [Fact]
    public async Task ResetPassword_WhenTokenValid_ConsumesAtomicallyResetsPasswordRevokesAllSessionsAndAudits()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = CreateActiveUser();
        var hash = SHA256.HashData("valid-raw-token"u8);
        var token = PasswordResetToken.Create(user.Id, hash, _clock.GetUtcNow().AddMinutes(-10));

        _tokenGenerator.ComputeHash("valid-raw-token").Returns(hash);
        _resetTokenRepo.FindByTokenHashAsync(hash, ct).Returns(new PasswordResetTokenLookup(token, user));
        _resetTokenRepo.TryConsumeAsync(token.Id, _clock.GetUtcNow(), ct).Returns(true);
        _userService.ResetPasswordAsync(user, _strongPassword, ct).Returns(Result.Success());
        _sessionRepo.RevokeAllSessionsAsync(user.Id, SessionRevocationReason.PasswordReset, _clock.GetUtcNow(), ct)
            .Returns(2);

        var handler = new ResetPasswordCommandHandler(
            _userService,
            _tokenGenerator,
            _resetTokenRepo,
            _sessionRepo,
            _securityEvents,
            _unitOfWork,
            _clientContext,
            _clock);

        var result = await handler.Handle(new ResetPasswordCommand("valid-raw-token", _strongPassword), ct);

        result.IsSuccess.ShouldBeTrue();
        await _userService.Received(1).ResetPasswordAsync(user, _strongPassword, ct);
        await _sessionRepo.Received(1).RevokeAllSessionsAsync(
            user.Id,
            SessionRevocationReason.PasswordReset,
            _clock.GetUtcNow(),
            ct);
        _securityEvents.Received(1).Add(Arg.Is<SecurityEvent>(e =>
            e.EventType == SecurityEventType.PasswordResetCompleted && e.UserId == user.Id));
        _securityEvents.Received(1).Add(Arg.Is<SecurityEvent>(e =>
            e.EventType == SecurityEventType.SessionsRevoked && e.UserId == user.Id));
    }

    [Fact]
    public async Task ResetPassword_WhenConcurrentRaceLosesConsume_ReturnsInvalidTokenWithoutResettingPassword()
    {
        var ct = TestContext.Current.CancellationToken;
        var user = CreateActiveUser();
        var hash = SHA256.HashData("raced-token"u8);
        var token = PasswordResetToken.Create(user.Id, hash, _clock.GetUtcNow().AddMinutes(-5));

        _tokenGenerator.ComputeHash("raced-token").Returns(hash);
        _resetTokenRepo.FindByTokenHashAsync(hash, ct).Returns(new PasswordResetTokenLookup(token, user));
        _resetTokenRepo.TryConsumeAsync(token.Id, _clock.GetUtcNow(), ct).Returns(false);

        var handler = new ResetPasswordCommandHandler(
            _userService,
            _tokenGenerator,
            _resetTokenRepo,
            _sessionRepo,
            _securityEvents,
            _unitOfWork,
            _clientContext,
            _clock);

        var result = await handler.Handle(new ResetPasswordCommand("raced-token", _strongPassword), ct);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe(IdentityErrors.Auth.InvalidPasswordResetToken.Code);
        await _userService.DidNotReceiveWithAnyArgs().ResetPasswordAsync(default!, default!, ct);
    }

    [Fact]
    public async Task CookieCsrfEndpointFilter_BlocksMissingHeaderAndUntrustedOrigins_AndAllowsValidWebRequests()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cors:AllowedOrigins:0"] = "http://localhost:8081",
            })
            .Build();

        var filter = new CookieCsrfEndpointFilter(config);
        var nextCalled = false;

        EndpointFilterDelegate next = _ =>
        {
            nextCalled = true;
            return ValueTask.FromResult<object?>("ok");
        };

        // 1. Missing X-Nosu-Client -> 403
        var missingHeaderCtx = CreateFilterContext("https", "app.nosu.com", origin: "https://app.nosu.com", clientHeader: null);
        var missingResult = await filter.InvokeAsync(missingHeaderCtx, next);
        missingResult.ShouldBeOfType<ProblemHttpResult>().StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        nextCalled.ShouldBeFalse();

        // 2. Sibling subdomain origin -> 403
        var subdomainCtx = CreateFilterContext("https", "app.nosu.com", origin: "https://evil.nosu.com", clientHeader: "web");
        var subdomainResult = await filter.InvokeAsync(subdomainCtx, next);
        subdomainResult.ShouldBeOfType<ProblemHttpResult>().StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        nextCalled.ShouldBeFalse();

        // 3. Same-origin + X-Nosu-Client: web -> passes
        var sameOriginCtx = CreateFilterContext("https", "app.nosu.com", origin: "https://app.nosu.com", clientHeader: "web");
        var sameOriginResult = await filter.InvokeAsync(sameOriginCtx, next);
        sameOriginResult.ShouldBe("ok");
        nextCalled.ShouldBeTrue();

        // 4. Configured dev origin + X-Nosu-Client: web -> passes
        nextCalled = false;
        var devOriginCtx = CreateFilterContext("http", "localhost:5189", origin: "http://localhost:8081", clientHeader: "web");
        var devOriginResult = await filter.InvokeAsync(devOriginCtx, next);
        devOriginResult.ShouldBe("ok");
        nextCalled.ShouldBeTrue();
    }

    private static DefaultEndpointFilterInvocationContext CreateFilterContext(
        string scheme,
        string host,
        string? origin,
        string? clientHeader)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = scheme;
        httpContext.Request.Host = new HostString(host);

        if (origin is not null)
        {
            httpContext.Request.Headers["Origin"] = origin;
        }

        if (clientHeader is not null)
        {
            httpContext.Request.Headers[CookieCsrfEndpointFilter.ClientHeaderName] = clientHeader;
        }

        return new DefaultEndpointFilterInvocationContext(httpContext);
    }
}
