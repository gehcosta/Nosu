using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Nosu.Modules.Identity.Application.Abstractions;
using Nosu.Modules.Identity.Domain.Sessions;
using Nosu.Modules.Identity.Infrastructure.IdentityCore;
using Nosu.Modules.Identity.Infrastructure.Security;
using Nosu.SharedKernel;
using Shouldly;
using Xunit;

namespace Nosu.Modules.Identity.UnitTests.Infrastructure;

public sealed class IdentityInfrastructureTests
{
    private static readonly DateTimeOffset _now = new(2026, 11, 29, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Argon2idPasswordHasher_HashAndVerify_ProducesDistinctPhcHashesAndVerifiesSpaces()
    {
        using var hasher = new Argon2idPasswordHasher(Options.Create(new PasswordHashingOptions
        {
            MemorySizeKiB = 1024,
            Iterations = 1,
            DegreeOfParallelism = 1,
        }));

        const string password = " Minha Casa # Nosu 2026 ";
        var hash1 = hasher.Hash(password);
        var hash2 = hasher.Hash(password);

        hash1.ShouldStartWith("$argon2id$v=19$m=1024,t=1,p=1$");
        hash2.ShouldStartWith("$argon2id$v=19$m=1024,t=1,p=1$");
        hash1.ShouldNotBe(hash2);
        hash1.ShouldNotContain(password);

        hasher.Verify(password, hash1).ShouldBe(PasswordVerificationOutcome.Success);
        hasher.Verify(password.Trim(), hash1).ShouldBe(PasswordVerificationOutcome.Failed);
        hasher.Verify("Wrong#Pass2026", hash1).ShouldBe(PasswordVerificationOutcome.Failed);
        hasher.Verify(password, hash1 + "x").ShouldBe(PasswordVerificationOutcome.Failed);
    }

    [Fact]
    public void Argon2idPasswordHasher_WhenStoredParametersAreLower_ReturnsSuccessRehashNeeded()
    {
        using var weakHasher = new Argon2idPasswordHasher(Options.Create(new PasswordHashingOptions
        {
            MemorySizeKiB = 512,
            Iterations = 1,
            DegreeOfParallelism = 1,
        }));
        using var strongHasher = new Argon2idPasswordHasher(Options.Create(new PasswordHashingOptions
        {
            MemorySizeKiB = 2048,
            Iterations = 2,
            DegreeOfParallelism = 1,
        }));

        var oldHash = weakHasher.Hash("Casa#Nosu2026");

        var outcome = strongHasher.Verify("Casa#Nosu2026", oldHash);

        outcome.ShouldBe(PasswordVerificationOutcome.SuccessRehashNeeded);
    }

    [Fact]
    public void Argon2idPasswordHasher_WithDefaultOwaspParameters_HashesAndVerifiesSuccessfully()
    {
        using var hasher = new Argon2idPasswordHasher(Options.Create(new PasswordHashingOptions()));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var hash = hasher.Hash("Minha Casa # Nosu 2026");
        sw.Stop();

        hash.ShouldStartWith("$argon2id$v=19$m=19456,t=2,p=1$");
        hasher.Verify("Minha Casa # Nosu 2026", hash).ShouldBe(PasswordVerificationOutcome.Success);
        TestContext.Current.SendDiagnosticMessage(
            $"Argon2id benchmark (m=19456, t=2, p=1): {sw.Elapsed.TotalMilliseconds:F1} ms");
    }

    [Fact]
    public void CommonPasswordList_DetectsCommonPasswordsCaseInsensitively()
    {
        var list = new CommonPasswordList();

        list.IsCommon("Password@123").ShouldBeTrue();
        list.IsCommon("password@123").ShouldBeTrue();
        list.IsCommon("SENHA@123").ShouldBeTrue();
        list.IsCommon("Minha Casa # Unica 9876").ShouldBeFalse();
    }

    [Fact]
    public void JwtAccessTokenIssuer_IssuesMinimalClaimsAndResolvesSessionId()
    {
        var clock = new FakeTimeProvider(_now);
        var jwtOptions = Options.Create(new JwtOptions
        {
            Issuer = "nosu-api",
            Audience = "nosu-app",
            SigningKey = "super-secret-signing-key-at-least-32-bytes-long",
            AccessTokenLifetimeMinutes = 15,
            ClockSkewSeconds = 30,
        });

        var issuer = new JwtAccessTokenIssuer(jwtOptions, clock);
        var userId = UserId.New();
        var sessionId = UserSessionId.New();

        var issued = issuer.Issue(userId, "ana@exemplo.com", sessionId);

        issued.ExpiresAt.ShouldBe(_now.AddMinutes(15));

        var handler = new JsonWebTokenHandler();
        var jwt = handler.ReadJsonWebToken(issued.Token);

        jwt.Alg.ShouldBe("HS256");
        jwt.GetClaim(JwtRegisteredClaimNames.Sub).Value.ShouldBe(userId.Value.ToString());
        jwt.GetClaim(JwtRegisteredClaimNames.Email).Value.ShouldBe("ana@exemplo.com");
        jwt.GetClaim(JwtRegisteredClaimNames.Sid).Value.ShouldBe(sessionId.Value.ToString());
        jwt.GetClaim(JwtRegisteredClaimNames.Jti).Value.ShouldNotBeNullOrWhiteSpace();
        jwt.TryGetClaim("roles", out _).ShouldBeFalse();
        jwt.TryGetClaim("permissions", out _).ShouldBeFalse();

        issuer.TryResolveSessionId(issued.Token, out var resolvedSessionId).ShouldBeTrue();
        resolvedSessionId.ShouldBe(sessionId);

        clock.Advance(TimeSpan.FromMinutes(16));
        issuer.TryResolveSessionId(issued.Token, out _).ShouldBeFalse();
    }

    [Fact]
    public void RefreshTokenGenerator_Produces256BitOpaqueTokensAndDeterministicSha256Hash()
    {
        var generator = new RefreshTokenGenerator();

        var token1 = generator.Generate();
        var token2 = generator.Generate();

        token1.RawToken.ShouldNotBe(token2.RawToken);
        token1.TokenHash.Length.ShouldBe(32);
        generator.ComputeHash(token1.RawToken).ShouldBe(token1.TokenHash);
    }

    [Fact]
    public void JwtOptionsValidator_RejectsShortOrMissingSigningKey()
    {
        var validator = new JwtOptionsValidator();

        var emptyResult = validator.Validate(null, new JwtOptions { SigningKey = string.Empty });
        var shortResult = validator.Validate(null, new JwtOptions { SigningKey = "too-short" });
        var validResult = validator.Validate(null, new JwtOptions
        {
            SigningKey = "this-key-is-definitely-at-least-32-bytes-long!",
        });

        emptyResult.Failed.ShouldBeTrue();
        shortResult.Failed.ShouldBeTrue();
        validResult.Succeeded.ShouldBeTrue();
    }
}
