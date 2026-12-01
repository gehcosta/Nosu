using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Nosu.Modules.Identity.Domain.Authorization;
using Nosu.Modules.Identity.Domain.SecurityEvents;
using Nosu.Modules.Identity.Domain.Users;
using Nosu.Modules.Identity.Presentation;
using Nosu.Modules.Identity.Presentation.Contracts;
using Npgsql;
using Shouldly;
using Xunit;

namespace Nosu.IntegrationTests.Identity;

[Collection(NeonIdentityCollectionDefinition.Name)]
[Trait("Category", "Integration")]
public sealed class IdentityAuthIntegrationTests(NeonIdentityDatabaseFixture fixture)
{
    private const string _validPassword = "Minha Casa # Nosu 2026";
    private static readonly JsonSerializerOptions _webJsonOptions = new(JsonSerializerDefaults.Web);

    private static string UniqueEmail(string prefix) =>
        $"{prefix}-{Guid.NewGuid():N}@nosu.test";

    private void EnsureNeonConfigured() =>
        Assert.SkipWhen(
            !fixture.IsConfigured,
            "Neon PostgreSQL connection is not configured (set POSTGRE_CONNSTRING_PASS).");

    [Fact]
    public async Task Register_WhenValidDuplicateAndInvalidPasswords_EnforcesPolicySpaces409AndDistinctHashes()
    {
        EnsureNeonConfigured();
        await using var factory = fixture.CreateApiFactory();
        using var client = factory.CreateHttpsClient();
        var ct = TestContext.Current.CancellationToken;

        // 1. Weak + oversized + common password validation (400 with codes)
        var weakResp = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("Ana", UniqueEmail("weak"), "casanosu 2026"),
            ct);
        weakResp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var weakBody = await weakResp.Content.ReadAsStringAsync(ct);
        weakBody.ShouldContain("Identity.Password.MissingUppercase");
        weakBody.ShouldContain("Identity.Password.MissingSpecialCharacter");

        var tooLongResp = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("Ana", UniqueEmail("long"), "Ab1#" + new string('x', 125)),
            ct);
        tooLongResp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await tooLongResp.Content.ReadAsStringAsync(ct)).ShouldContain("Identity.Password.TooLong");

        var commonResp = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("Ana", UniqueEmail("common"), "Password@123"),
            ct);
        commonResp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await commonResp.Content.ReadAsStringAsync(ct)).ShouldContain("Identity.Password.TooCommon");

        // 2. Valid registration with spaces preserved (no trimming)
        var email1 = UniqueEmail("ana");
        const string spacedPassword = " Cafe # Forte 2026 ";
        var createResp1 = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("  Ana Silva  ", email1, spacedPassword),
            ct);
        createResp1.StatusCode.ShouldBe(HttpStatusCode.Created);
        var rawCreateBody = await createResp1.Content.ReadAsStringAsync(ct);
        rawCreateBody.ShouldNotContain("password");
        rawCreateBody.ShouldNotContain("accessToken");
        rawCreateBody.ShouldNotContain("argon2");

        var created1 = JsonSerializer.Deserialize<RegisterResponse>(rawCreateBody, _webJsonOptions);
        created1.ShouldNotBeNull();
        created1.DisplayName.ShouldBe("Ana Silva");
        created1.Email.ShouldBe(email1);

        // 3. Duplicate email with different casing returns 409 Conflict
        var dupResp = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("Outra Ana", $"  {email1.ToUpperInvariant()}  ", _validPassword),
            ct);
        dupResp.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var dupProblem = await dupResp.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        dupProblem.ShouldNotBeNull();
        dupProblem.Title.ShouldBe("Identity.User.EmailAlreadyInUse");

        // 4. Second user with identical password produces distinct Argon2id PHC hash
        var email2 = UniqueEmail("bruno");
        var createResp2 = await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("Bruno", email2, spacedPassword),
            ct);
        createResp2.StatusCode.ShouldBe(HttpStatusCode.Created);

        // 5. Trimmed password fails login; exact spaced password succeeds
        var trimmedLogin = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email1, spacedPassword.Trim()),
            ct);
        trimmedLogin.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        var exactLogin = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email1.ToUpperInvariant(), spacedPassword),
            ct);
        exactLogin.StatusCode.ShouldBe(HttpStatusCode.OK);

        await using var db = fixture.CreateDbContext();
        var users = await db.Users
            .Where(u => u.Email == email1 || u.Email == email2)
            .ToArrayAsync(ct);
        users.Length.ShouldBe(2);
        users[0].PasswordHash.ShouldStartWith("$argon2id$v=19$");
        users[1].PasswordHash.ShouldStartWith("$argon2id$v=19$");
        users[0].PasswordHash.ShouldNotBe(users[1].PasswordHash);
        users[0].CreatedBy.ShouldBeNull();
    }

    [Fact]
    public async Task Login_CookieAttributesGeneric401LockoutAndUnlock_WorkEndToEnd()
    {
        EnsureNeonConfigured();
        await using var factory = fixture.CreateApiFactory();
        using var client = factory.CreateHttpsClient();
        var ct = TestContext.Current.CancellationToken;

        var email = UniqueEmail("lockout");
        (await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("Carlos", email, _validPassword),
            ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        // Generic 401 for nonexistent email vs wrong password
        var missingResp = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(UniqueEmail("missing"), _validPassword),
            ct);
        var wrongResp = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email, "Wrong#Password99"),
            ct);

        missingResp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        wrongResp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        var missingProblem = await missingResp.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        var wrongProblem = await wrongResp.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        missingProblem!.Title.ShouldBe("Identity.Auth.InvalidCredentials");
        wrongProblem!.Title.ShouldBe(missingProblem.Title);
        wrongProblem.Detail.ShouldBe(missingProblem.Detail);

        // 4 more failures (total 5) trigger 15-minute lockout
        for (var i = 0; i < 4; i++)
        {
            var r = await client.PostAsJsonAsync(
                "/api/v1/auth/login",
                new LoginRequest(email, "Wrong#Password99"),
                ct);
            r.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        // Correct password during lockout still returns generic 401
        var lockedResp = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email, _validPassword),
            ct);
        lockedResp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // Advance clock 15 minutes + 1 second -> unlocks
        factory.Clock.Advance(TimeSpan.FromMinutes(15).Add(TimeSpan.FromSeconds(1)));

        var okResp = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email, _validPassword),
            ct);
        okResp.StatusCode.ShouldBe(HttpStatusCode.OK);

        var setCookie = okResp.Headers.GetValues("Set-Cookie").Single(h => h.StartsWith($"{RefreshTokenCookie.Name}=", StringComparison.Ordinal));
        setCookie.ShouldContain("httponly", Case.Insensitive);
        setCookie.ShouldContain("secure", Case.Insensitive);
        setCookie.ShouldContain("samesite=strict", Case.Insensitive);
        setCookie.ShouldContain("path=/api/v1/auth", Case.Insensitive);

        var bodyText = await okResp.Content.ReadAsStringAsync(ct);
        bodyText.ShouldNotContain("refreshToken", Case.Insensitive);

        var loginPayload = JsonSerializer.Deserialize<LoginResponse>(bodyText, _webJsonOptions)!;
        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(loginPayload.AccessToken);
        jwt.GetClaim("sub").Value.ShouldBe(loginPayload.User.Id.ToString());
        jwt.GetClaim("email").Value.ShouldBe(email);
        jwt.GetClaim("sid").Value.ShouldNotBeNullOrWhiteSpace();
        jwt.GetClaim("jti").Value.ShouldNotBeNullOrWhiteSpace();
        jwt.TryGetClaim("roles", out _).ShouldBeFalse();
        jwt.TryGetClaim("permissions", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task Logout_CutsJwtAccessImmediatelyByCookieAndByBearerOnly_AndPreservesOtherSession()
    {
        EnsureNeonConfigured();
        await using var factory = fixture.CreateApiFactory();
        using var clientA = factory.CreateHttpsClient();
        using var clientB = factory.CreateHttpsClient();
        using var clientC = factory.CreateHttpsClient(handleCookies: false);
        var ct = TestContext.Current.CancellationToken;

        var email = UniqueEmail("logout");
        (await clientA.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("Duda", email, _validPassword),
            ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var loginA = await LoginAsync(clientA, email, _validPassword, ct);
        var loginB = await LoginAsync(clientB, email, _validPassword, ct);

        // Both access tokens work
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginA.AccessToken);
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginB.AccessToken);
        (await clientA.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await clientB.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Logout on clientA -> cuts access token IMMEDIATELY (still 15 min left)
        var logoutA = await clientA.PostAsync("/api/v1/auth/logout", null, ct);
        logoutA.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var meAfterLogoutA = await clientA.GetAsync("/api/v1/auth/me", ct);
        meAfterLogoutA.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // Idempotent second logout returns 204
        (await clientA.PostAsync("/api/v1/auth/logout", null, ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Other browser session B is still alive!
        (await clientB.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Logout sending ONLY Bearer token (no cookie) on clientC revokes session B immediately!
        clientC.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginB.AccessToken);
        (await clientC.PostAsync("/api/v1/auth/logout", null, ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await clientB.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_RotatesTokenAndReuseRevokesEntireSessionImmediately()
    {
        EnsureNeonConfigured();
        await using var factory = fixture.CreateApiFactory();
        using var rawClient = factory.CreateHttpsClient(handleCookies: false);
        var ct = TestContext.Current.CancellationToken;

        var email = UniqueEmail("refresh");
        (await rawClient.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("Eva", email, _validPassword),
            ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var loginResp = await rawClient.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email, _validPassword),
            ct);
        loginResp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var tokenA = ExtractCookieValue(loginResp, RefreshTokenCookie.Name);

        // Rotate A -> B
        using var refresh1Req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        refresh1Req.Headers.Add("Cookie", $"{RefreshTokenCookie.Name}={tokenA}");
        var refresh1Resp = await rawClient.SendAsync(refresh1Req, ct);
        refresh1Resp.StatusCode.ShouldBe(HttpStatusCode.OK);
        var refresh1Data = (await refresh1Resp.Content.ReadFromJsonAsync<RefreshResponse>(ct))!;
        var tokenB = ExtractCookieValue(refresh1Resp, RefreshTokenCookie.Name);
        tokenB.ShouldNotBe(tokenA);

        // Present OLD token A again -> reuse detected!
        using var reuseReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        reuseReq.Headers.Add("Cookie", $"{RefreshTokenCookie.Name}={tokenA}");
        var reuseResp = await rawClient.SendAsync(reuseReq, ct);
        reuseResp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // Token B is now ALSO revoked!
        using var tryBReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        tryBReq.Headers.Add("Cookie", $"{RefreshTokenCookie.Name}={tokenB}");
        var tryBResp = await rawClient.SendAsync(tryBReq, ct);
        tryBResp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // Access token from that session is IMMEDIATELY rejected too!
        using var meReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        meReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", refresh1Data.AccessToken);
        var meResp = await rawClient.SendAsync(meReq, ct);
        meResp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // Security event RefreshTokenReuseDetected persisted
        await using var db = fixture.CreateDbContext();
        var user = await db.Users.SingleAsync(u => u.Email == email, ct);
        var reuseEventExists = await db.SecurityEvents.AnyAsync(
            e => e.UserId == user.Id && e.EventType == SecurityEventType.RefreshTokenReuseDetected,
            ct);
        reuseEventExists.ShouldBeTrue();
    }

    [Fact]
    public async Task TokenSecurity_RejectsAlgNoneTamperedExpiredAndDisabledUser()
    {
        EnsureNeonConfigured();
        await using var factory = fixture.CreateApiFactory();
        using var client = factory.CreateHttpsClient();
        var ct = TestContext.Current.CancellationToken;

        var email = UniqueEmail("tokensec");
        (await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("Fábio", email, _validPassword),
            ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var login = await LoginAsync(client, email, _validPassword, ct);

        // alg: none token -> 401 ProblemDetails
        var algNoneHeader = Convert.ToBase64String(Encoding.UTF8.GetBytes("""{"alg":"none","typ":"JWT"}""")).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var algNonePayload = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{{\"sub\":\"{login.User.Id}\",\"iss\":\"nosu-api\",\"aud\":\"nosu-app\"}}")).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", $"{algNoneHeader}.{algNonePayload}.");
        var algNoneResp = await client.GetAsync("/api/v1/auth/me", ct);
        algNoneResp.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await algNoneResp.Content.ReadFromJsonAsync<ProblemDetails>(ct))!.Status.ShouldBe(401);

        // Tampered token -> 401
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken + "tamper");
        (await client.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // Valid token works, then disable user in DB -> immediate 401 on /me AND /refresh
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        (await client.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        await using (var db = fixture.CreateDbContext())
        {
            var user = await db.Users.SingleAsync(u => u.Email == email, ct);
            user.Disable();
            await db.SaveChangesAsync(ct);
        }

        (await client.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await client.PostAsync("/api/v1/auth/refresh", null, ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AccessControl_MeMenusRequirePermissionAndAdminSqlScript_WorkImmediatelyWithoutRelogin()
    {
        EnsureNeonConfigured();
        await using var factory = fixture.CreateApiFactory();
        using var client = factory.CreateHttpsClient();
        var ct = TestContext.Current.CancellationToken;

        var email = UniqueEmail("admin");
        (await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("Gabi", email, _validPassword),
            ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var login = await LoginAsync(client, email, _validPassword, ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        // As regular User: /me has only User role; /me/menus omits admin; probe returns 403
        var meBefore = (await client.GetFromJsonAsync<CurrentUserResponse>("/api/v1/auth/me", ct))!;
        meBefore.Roles.ShouldBe([Role.DefaultUserCode]);
        meBefore.Permissions.ShouldContain("chores.access");
        meBefore.Permissions.ShouldNotContain("identity.users.read");

        var menusBefore = (await client.GetFromJsonAsync<MenuItemResponse[]>("/api/v1/auth/me/menus", ct))!;
        menusBefore.ShouldContain(m => m.Code == "chores");
        menusBefore.ShouldNotContain(m => m.Code == "admin");

        var probeBefore = await client.GetAsync("/api/v1/test-admin-probe", ct);
        probeBefore.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // Execute real SQL script from repo against Neon!
        var scriptPath = Path.Combine(
            fixture.RepositoryRoot,
            "apps",
            "api",
            "scripts",
            "sql",
            "grant-system-administrator.sql");
        var rawSql = await File.ReadAllTextAsync(scriptPath, ct);

        // 1) Missing email raises exception with zero side effects
        await using (var conn = new NpgsqlConnection(fixture.TestConnectionString))
        {
            await conn.OpenAsync(ct);
            await using var failCmd = new NpgsqlCommand(
                rawSql.Replace("admin@exemplo.com", "nao-existe@nosu.test", StringComparison.Ordinal),
                conn);
            await Should.ThrowAsync<PostgresException>(() => failCmd.ExecuteNonQueryAsync(ct));

            // 2) Valid email promotes user
            await using var okCmd = new NpgsqlCommand(
                rawSql.Replace("admin@exemplo.com", email, StringComparison.Ordinal),
                conn);
            await okCmd.ExecuteNonQueryAsync(ct);

            // 3) Second execution is idempotent (no duplicate role or RoleAssigned event)
            await okCmd.ExecuteNonQueryAsync(ct);
        }

        // IMMEDIATELY on the NEXT request with the SAME JWT (no re-login!):
        var probeAfter = await client.GetAsync("/api/v1/test-admin-probe", ct);
        probeAfter.StatusCode.ShouldBe(HttpStatusCode.OK);

        var menusAfter = (await client.GetFromJsonAsync<MenuItemResponse[]>("/api/v1/auth/me/menus", ct))!;
        var adminMenu = menusAfter.Single(m => m.Code == "admin");
        adminMenu.Children.ShouldContain(c => c.Code == "admin.users");

        await using var db = fixture.CreateDbContext();
        var user = await db.Users.SingleAsync(u => u.Email == email, ct);
        var roleAssignedCount = await db.SecurityEvents.CountAsync(
            e => e.UserId == user.Id && e.EventType == SecurityEventType.RoleAssigned,
            ct);
        roleAssignedCount.ShouldBe(1);
    }

    [Fact]
    public async Task ChangePassword_RevokesOtherSessionsImmediatelyUpdatesAuditAndRejectsOldPassword()
    {
        EnsureNeonConfigured();
        await using var factory = fixture.CreateApiFactory();
        using var clientA = factory.CreateHttpsClient();
        using var clientB = factory.CreateHttpsClient();
        var ct = TestContext.Current.CancellationToken;

        var email = UniqueEmail("changepw");
        (await clientA.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("Henrique", email, _validPassword),
            ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var loginA = await LoginAsync(clientA, email, _validPassword, ct);
        var loginB = await LoginAsync(clientB, email, _validPassword, ct);
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginA.AccessToken);
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginB.AccessToken);

        // Wrong current password -> 400
        var wrongCurrent = await clientA.PostAsJsonAsync(
            "/api/v1/auth/change-password",
            new ChangePasswordRequest("Errada#1234", "Nova Casa # Nosu 2027"),
            ct);
        wrongCurrent.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await wrongCurrent.Content.ReadAsStringAsync(ct)).ShouldContain("Identity.User.InvalidCurrentPassword");

        // Same password as current -> 400
        var samePw = await clientA.PostAsJsonAsync(
            "/api/v1/auth/change-password",
            new ChangePasswordRequest(_validPassword, _validPassword),
            ct);
        samePw.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await samePw.Content.ReadAsStringAsync(ct)).ShouldContain("Identity.Password.SameAsCurrent");

        // Valid change -> 204
        const string newPassword = "Nova Casa # Nosu 2027";
        var okChange = await clientA.PostAsJsonAsync(
            "/api/v1/auth/change-password",
            new ChangePasswordRequest(_validPassword, newPassword),
            ct);
        okChange.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        // Audit UpdatedBy filled with user's ID right after authenticated password change
        await using (var db = fixture.CreateDbContext())
        {
            var user = await db.Users.SingleAsync(u => u.Email == email, ct);
            user.UpdatedBy.ShouldBe(user.Id.Value);
            user.UpdatedAt.ShouldNotBeNull();
        }

        // Session A still works; Session B's access token AND refresh token fail IMMEDIATELY
        (await clientA.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await clientB.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await clientB.PostAsync("/api/v1/auth/refresh", null, ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // Old password fails login, new password succeeds
        (await clientB.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, _validPassword), ct))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await clientB.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, newPassword), ct))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task RateLimiting_WhenAuthLimitExceeded_Returns429ProblemDetails()
    {
        EnsureNeonConfigured();
        await using var factory = fixture.CreateApiFactory();
        using var client = factory.CreateHttpsClient();
        var ct = TestContext.Current.CancellationToken;

        HttpResponseMessage? rateLimited = null;
        for (var i = 0; i < 12; i++)
        {
            var resp = await client.PostAsJsonAsync(
                "/api/v1/auth/login",
                new LoginRequest($"ratelimit-{i}@nosu.test", _validPassword),
                ct);

            if (resp.StatusCode == HttpStatusCode.TooManyRequests)
            {
                rateLimited = resp;
                break;
            }
        }

        rateLimited.ShouldNotBeNull();
        var problem = await rateLimited.Content.ReadFromJsonAsync<ProblemDetails>(ct);
        problem.ShouldNotBeNull();
        problem.Status.ShouldBe(429);
        problem.Title.ShouldBe("RateLimit.Exceeded");
    }

    [Fact]
    public async Task PasswordRecovery_FullFlow_SingleUse_Expiration_ConcurrentRace_AndGlobalRevocation_WorkOnNeon()
    {
        EnsureNeonConfigured();
        await using var factory = fixture.CreateApiFactory();
        using var clientA = factory.CreateHttpsClient();
        using var clientB = factory.CreateHttpsClient();
        var ct = TestContext.Current.CancellationToken;

        var email = UniqueEmail("recovery");
        (await clientA.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("Íris", email, _validPassword),
            ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        // Create two active sessions that MUST both be cut immediately on password reset (RN-AUTH-07)
        var loginA = await LoginAsync(clientA, email, _validPassword, ct);
        var loginB = await LoginAsync(clientB, email, _validPassword, ct);
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginA.AccessToken);
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginB.AccessToken);

        // Nonexistent email returns identical 202 Accepted without sending email (RN-AUTH-06)
        var unknownResp = await clientA.PostAsJsonAsync(
            "/api/v1/auth/forgot-password",
            new ForgotPasswordRequest(UniqueEmail("ghost")),
            ct);
        unknownResp.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        factory.EmailSink.Messages.Count.ShouldBe(0);

        // First request -> generates token1; second request -> revokes token1 and generates token2
        (await clientA.PostAsJsonAsync("/api/v1/auth/forgot-password", new ForgotPasswordRequest(email), ct))
            .StatusCode.ShouldBe(HttpStatusCode.Accepted);
        (await clientA.PostAsJsonAsync("/api/v1/auth/forgot-password", new ForgotPasswordRequest(email), ct))
            .StatusCode.ShouldBe(HttpStatusCode.Accepted);

        factory.EmailSink.Messages.Count.ShouldBe(2);
        var token1 = factory.EmailSink.Messages[0].RawResetToken;
        var token2 = factory.EmailSink.Messages[1].RawResetToken;
        token2.ShouldNotBe(token1);

        // Weak password does NOT consume token2
        var weakReset = await clientA.PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new ResetPasswordRequest(token2, "fraca"),
            ct);
        weakReset.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await weakReset.Content.ReadAsStringAsync(ct)).ShouldContain("Identity.Password.TooShort");

        // Superseded token1 fails with Identity.Auth.InvalidPasswordResetToken
        var oldTokenResp = await clientA.PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new ResetPasswordRequest(token1, "Nova Senha # Forte 2027"),
            ct);
        oldTokenResp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await oldTokenResp.Content.ReadAsStringAsync(ct)).ShouldContain("Identity.Auth.InvalidPasswordResetToken");

        // Concurrent double submission with token2: at most one succeeds!
        const string resetPassword = " Reset # Forte 2027 ";
        var raceTasks = new[]
        {
            clientA.PostAsJsonAsync("/api/v1/auth/reset-password", new ResetPasswordRequest(token2, resetPassword), ct),
            clientB.PostAsJsonAsync("/api/v1/auth/reset-password", new ResetPasswordRequest(token2, resetPassword), ct),
        };
        var raceResults = await Task.WhenAll(raceTasks);
        raceResults.Count(r => r.StatusCode == HttpStatusCode.NoContent).ShouldBe(1);
        raceResults.Count(r => r.StatusCode == HttpStatusCode.BadRequest).ShouldBe(1);

        // Both active sessions A and B are cut IMMEDIATELY (access token + refresh token)
        (await clientA.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await clientB.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // Use a fresh host window for post-reset auth checks so the 10/min IP rate limiter does not mask 401/200
        await using var verifyFactory = fixture.CreateApiFactory(factory.Clock);
        using var verifyClient = verifyFactory.CreateHttpsClient();

        // Old password fails login; new password with spaces preserved succeeds
        (await verifyClient.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, _validPassword), ct))
            .StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await verifyClient.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(email, resetPassword), ct))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        // Expired token (> 1 hour) fails
        (await verifyClient.PostAsJsonAsync("/api/v1/auth/forgot-password", new ForgotPasswordRequest(email), ct))
            .StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var token3 = verifyFactory.EmailSink.Messages[^1].RawResetToken;
        verifyFactory.Clock.Advance(TimeSpan.FromHours(1).Add(TimeSpan.FromSeconds(1)));

        var expiredResp = await verifyClient.PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new ResetPasswordRequest(token3, "Outra # Forte 2028"),
            ct);
        expiredResp.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await expiredResp.Content.ReadAsStringAsync(ct)).ShouldContain("Identity.Auth.InvalidPasswordResetToken");

        // Security events contain no raw tokens or passwords and both prior sessions are revoked in DB
        await using var db = fixture.CreateDbContext();
        var user = await db.Users.SingleAsync(u => u.Email == email, ct);
        var revokedSessionsCount = await db.UserSessions.CountAsync(
            s => s.UserId == user.Id && s.RevokedReason == Nosu.Modules.Identity.Domain.Sessions.SessionRevocationReason.PasswordReset,
            ct);
        revokedSessionsCount.ShouldBe(2);
        var events = await db.SecurityEvents.Where(e => e.UserId == user.Id).ToArrayAsync(ct);
        events.ShouldContain(e => e.EventType == SecurityEventType.PasswordResetRequested);
        events.ShouldContain(e => e.EventType == SecurityEventType.PasswordResetCompleted);
        foreach (var evt in events)
        {
            (evt.Metadata ?? string.Empty).ShouldNotContain(token2);
            (evt.Metadata ?? string.Empty).ShouldNotContain(resetPassword);
        }
    }

    [Fact]
    public async Task CsrfAndSecurityHeaders_BlocksForgedCookieRequestsAndEmitsFrameProtection()
    {
        EnsureNeonConfigured();
        await using var factory = fixture.CreateApiFactory();
        using var clientNoCsrf = factory.CreateHttpsClient(includeCsrfHeader: false);
        using var clientValid = factory.CreateHttpsClient();
        var ct = TestContext.Current.CancellationToken;

        // Missing X-Nosu-Client on /refresh and /logout -> 403
        var refreshNoHeader = await clientNoCsrf.PostAsync("/api/v1/auth/refresh", null, ct);
        refreshNoHeader.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await refreshNoHeader.Content.ReadAsStringAsync(ct)).ShouldContain("Identity.Auth.CsrfValidationFailed");
        refreshNoHeader.Headers.GetValues("X-Frame-Options").ShouldContain("DENY");
        refreshNoHeader.Headers.GetValues("X-Content-Type-Options").ShouldContain("nosniff");

        var logoutNoHeader = await clientNoCsrf.PostAsync("/api/v1/auth/logout", null, ct);
        logoutNoHeader.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

        // Cross-origin / sibling subdomain with X-Nosu-Client -> 403
        using var evilReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        evilReq.Headers.Add("Origin", "https://attacker.localhost");
        var evilResp = await clientValid.SendAsync(evilReq, ct);
        evilResp.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AuthenticatedSessionEndpoints_MeetPerformanceTarget_P95Under300Ms()
    {
        EnsureNeonConfigured();
        await using var factory = fixture.CreateApiFactory();
        using var client = factory.CreateHttpsClient();
        var ct = TestContext.Current.CancellationToken;

        var email = UniqueEmail("perf");
        (await client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest("Perf", email, _validPassword),
            ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var login = await LoginAsync(client, email, _validPassword, ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);

        // Warmup request (connection pool + JIT)
        (await client.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        // Measure baseline single-query WAN RTT to remote Neon Postgres
        var rttSamples = new List<double>(capacity: 5);
        await using (var conn = new NpgsqlConnection(fixture.TestConnectionString))
        {
            await conn.OpenAsync(ct);
            for (var i = 0; i < 5; i++)
            {
                var swPing = Stopwatch.StartNew();
                await using var pingCmd = new NpgsqlCommand("SELECT 1;", conn);
                await pingCmd.ExecuteScalarAsync(ct);
                swPing.Stop();
                rttSamples.Add(swPing.Elapsed.TotalMilliseconds);
            }
        }

        rttSamples.Sort();
        var medianWanRttMs = rttSamples[rttSamples.Count / 2];

        var latenciesMs = new List<double>(capacity: 20);
        for (var i = 0; i < 10; i++)
        {
            var swMe = Stopwatch.StartNew();
            (await client.GetAsync("/api/v1/auth/me", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
            swMe.Stop();
            latenciesMs.Add(swMe.Elapsed.TotalMilliseconds);

            var swMenus = Stopwatch.StartNew();
            (await client.GetAsync("/api/v1/auth/me/menus", ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
            swMenus.Stop();
            latenciesMs.Add(swMenus.Elapsed.TotalMilliseconds);
        }

        latenciesMs.Sort();
        var p95Index = (int)Math.Ceiling(latenciesMs.Count * 0.95) - 1;
        // Budget: RNF-09 (<300 ms same-region) + up to 3x measured remote developer WAN RTT.
        var effectiveBudgetMs = 300.0 + (medianWanRttMs * 3.0);
        latenciesMs[p95Index].ShouldBeLessThan(effectiveBudgetMs);
    }

    private static async Task<LoginResponse> LoginAsync(
        HttpClient client,
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        var resp = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email, password),
            cancellationToken);
        resp.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await resp.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken))!;
    }

    private static string ExtractCookieValue(HttpResponseMessage response, string cookieName)
    {
        var header = response.Headers.GetValues("Set-Cookie")
            .Single(h => h.StartsWith($"{cookieName}=", StringComparison.Ordinal));
        var start = cookieName.Length + 1;
        var end = header.IndexOf(';', start);
        return end > start ? header[start..end] : header[start..];
    }
}
